using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

using SAP.Middleware.Connector; //Importar o conector SAP .NET

using System.IO;
using System.Net.Mail; //Importar para envio de e-mail na aplicação
using System.Net;

//O namespace System.Runtime.InteropServices fornece uma ampla variedade de membros que suportam a interoperabilidade e a invocação
//de serviços da plataforma sendo que é através desse namespace que usamos o atributo [DllImport] para definir
//os métodos de invocação da plataforma para acessar as APIs de código não gerenciado (COM+).
using System.Runtime.InteropServices;
using System.Threading;
using System.ComponentModel;

namespace BTCM_SAP
{
    static class Program
    {
        //Lista pública de feriados obtidos no SAP ECC 6.0
        static public List<Holiday_Get> holidays = new List<Holiday_Get>();

        //Arquivo de cotações
        static string arquivo = null;
        
        //Objeto para gravação/leitura de LOGS
        static DAO banco = new DAO();

        /// <summary>
        /// The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main(string[] args)
        {
            try 
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                //Executar a rotina completa
                executarRotina();
            }
            catch (Exception ex) {
                banco.inserirXML(ex.StackTrace, "Console", "N");
                gerarLog(ex);
            }
        }

        #region MÉTODOS DA APLICAÇÃO
        /// <summary>
        /// Método utilizado para executar a rotina completa...
        /// </summary>
        static private void executarRotina() {

            try
            {
                //Se a conexão não lançar uma exceção, você vai saber que a conexão foi estabelecida.
                //Se houver um problema com a conexão, a classe irá lançar uma exceção apropriada.
                SAPSystemConnect c = new SAPSystemConnect();
                RfcDestinationManager.RegisterDestinationConfiguration(c);
                RfcDestination rfcDest = null;
                rfcDest = RfcDestinationManager.GetDestination("DEV");

                RfcSessionManager.BeginContext(rfcDest); //iniciar contexto.
                baixarArquivo(rfcDest); //baixa o arquivo do BACEM.
                RfcSessionManager.EndContext(rfcDest); //fechar contexto.
                //enviarEMAIL("logoff do sistema SAP!");
                Application.Exit(); //Finaliza a aplicação.
            }
            catch (RfcCommunicationException ex)
            {
                //Inserir o log na tabela e enviar e-mail com o texto: "Falha na Comunicação SAP!"
                banco.inserirXML("Falha na Comunicação SAP!", "RCF Call", "S");
                enviarEMAIL("Falha na Comunicação SAP!");
                gerarLog(ex);
                Application.Exit();
            }
            catch (RfcLogonException ex)
            {
                //Inserir o log na tabela e enviar e-mail com o texto: "Falha no Login SAP!"
                banco.inserirXML("Falha no Login SAP!", "RCF Call", "S");
                enviarEMAIL("Falha no Login SAP!");
                gerarLog(ex);
                Application.Exit();
            }
            catch (RfcPassportException ex)
            {
                //Inserir o log na tabela e enviar e-mail com o texto: "Falha no Acesso ao SAP!"
                banco.inserirXML("Falha no Acesso ao SAP!", "RCF Call", "S");
                enviarEMAIL("Falha no Acesso ao SAP!");
                gerarLog(ex);
                Application.Exit();
            }
            catch (RfcFunctionNotFoundException ex)
            {
                //Inserir o log na tabela e enviar e-mail com o texto: "RFC não encontrada no SAP!"
                banco.inserirXML("RFC não encontrada no SAP!", "RCF Call", "S");
                enviarEMAIL("RFC não encontrada no SAP!");
                gerarLog(ex);
                Application.Exit();
            }
            catch (RfcServerAuthorizationException ex)
            {
                //Inserir o log na tabela e enviar e-mail com o texto: "Acesso não autorizado ao módulo de carga automática de taxas de conversão."
                banco.inserirXML("Acesso não autorizado ao módulo de carga automática de taxas de conversão.", "RCF Call", "S");
                enviarEMAIL("Acesso não autorizado ao módulo de carga automática de taxas de conversão.");
                gerarLog(ex);
                Application.Exit();
            }
            finally
            {
                Application.Exit();
            }
        }

        /// <summary>
        /// Método utilizado para baixar o arquivo de cotações do BACEM.
        /// NOVA URL: http://www4.bcb.gov.br/pec/taxas/batch/cotacaomoedas.asp?id=txtodas
        /// </summary>
        static private void baixarArquivo(RfcDestination prd)
        {
            try
            {
                //Se há conexão com a Internet.
                if (IsConnected())
                {
                    if (!Directory.Exists("C:\\arquivos_cotacao"))
                    {
                        Directory.CreateDirectory("C:\\arquivos_cotacao"); //Criar o diretório
                    }

                    //Executar a chamada de uma RFC para obter a lista de feriados no ano corrente.
                    obterFeriados(prd);
                    
                    DateTime dtDown = DateTime.Now.Date; //data atual da importação
                    dtDown = dtDown.AddDays(-1); //dia útil anterior a data atual
                    while (!VerificaDiaUtil(dtDown)) {
                        dtDown = dtDown.AddDays(-1); //dia útil anterior a data atual
                    }
                    
                    //Definir o nome do arquivo.
                    //Para isso deve-se manter o Region and Language com [Format=Portuguese(Brazil)] e [Location=Brazil]
                    arquivo = dtDown.ToShortDateString().Substring(6, 4) +
                              dtDown.ToShortDateString().Substring(3, 2) +
                              dtDown.ToShortDateString().Substring(0, 2) + ".csv";
                    
                    //Montar a URL.
                    Uri url = new Uri("http://www4.bcb.gov.br/Download/fechamento/" + arquivo);
                    
                    //Se a URL é válida.
                    if (UrlIsValid(url.ToString()))
                    {
                        //Baixar o arquivo.
                        if (!File.Exists("c:\\arquivos_cotacao\\" + arquivo))
                        {
                            //Adicionando as informações de PROXY e Credenciais do usuário da aplicação
                            WebProxy proxy = new WebProxy("inet-rj.petrobras.com.br", 8080);
                            proxy.Credentials = new NetworkCredential("SA_BTPCOTA", "SA_BTPCOTA0000");
                            
                            //Download do arquivo assincrono, ou seja, não bloqueia o processo principal
                            WebClient webClient = new WebClient();
                            webClient.Proxy = proxy; //adicionando as configurações de proxy para o download...
                            webClient.DownloadFile(url, "c:\\arquivos_cotacao\\" + arquivo);
                            banco.inserirXML("Download Completo!", arquivo, "S");
                            enviarEMAIL("Download Completo! " + "Realizado em: " + DateTime.Now.ToShortDateString() + " as " + DateTime.Now.ToShortTimeString());
                            gravarCotacoes(prd); //Gravar as cotações no SAP.
                        }
                        else
                        {
                            banco.inserirXML("Arquivo existente!", arquivo, "N");
                            //enviarEMAIL("Arquivo existente!");
                            Application.Exit();
                        }
                    }
                    else {
                        banco.inserirXML("URL inválida!", "http://www4.bcb.gov.br/Download/fechamento/" + arquivo, "N");
                        //enviarEMAIL("URL Inválida! " + "http://www4.bcb.gov.br/Download/fechamento/" + arquivo);
                        Application.Exit();
                    }
                }
                else //se não há conexão com a Internet
                {
                    //Inserir o log na tabela e enviar e-mail com o texto: "Servidor sem conexão com a Internet!"
                    banco.inserirXML("Servidor sem conexão com a Internet!", "Internet Connection", "N");
                    enviarEMAIL("Servidor sem conexão com a Internet!");
                    Application.Exit();
                }
            }
            catch (WebException ex)
            {
                if (ex.Response is HttpWebResponse)
                {
                    switch (((HttpWebResponse)ex.Response).StatusCode)
                    {
                        case HttpStatusCode.NotFound:
                            banco.inserirXML(ex.Message, "Internet Connection", "N");
                            gerarLog(ex);
                            break;
                        default:
                            throw ex;
                    }
                }
                else { gerarLog(ex); }
            }
            catch (UnauthorizedAccessException ex)
            {
                //Inserir o log na tabela  
                banco.inserirXML("Usuário não tem permissão de escrita no diretório (C:)", "Acesso restrito", "N");
                gerarLog(ex);
                Application.Exit();
            }
            catch (Exception ex) 
            {
                banco.inserirXML(ex.ToString(), "Erro", "N");
                gerarLog(ex);
                Application.Exit();
            }
        }
        
        /// <summary>
        /// Método utilizado para enviar E-mails (status da execução)
        /// </summary>
        static private void enviarEMAIL(string sTexto)
        {
            MailMessage mensagem = new MailMessage(); 
            SmtpClient cliente = new SmtpClient();

            try
            {
                mensagem.SubjectEncoding = System.Text.Encoding.UTF8;
                mensagem.Sender = new MailAddress("sa_btpcota@petrobras.com.br");
                mensagem.From = new MailAddress("sa_btpcota@petrobras.com.br");
                mensagem.To.Add(new MailAddress("jorgedoria.tecnenge@petrobras.com.br"));
                mensagem.To.Add(new MailAddress("joicenizer.TOPSERVICE@petrobras.com.br"));
                mensagem.To.Add(new MailAddress("anafirmino@petrobras.com.br"));

                mensagem.Subject = "BTCM - COTAÇÃO DE MOEDAS";
                mensagem.Body = sTexto;
                mensagem.IsBodyHtml = false;
                mensagem.Priority = MailPriority.High;

                cliente.Port = 25; //porta 587 é mais segura...
                cliente.Host = "smtp.petrobras.com.br"; //servidor SMTP da Petrobras para envio de e-mails ("epln01").
                cliente.EnableSsl = false;
                cliente.Credentials = new NetworkCredential("SA_BTPCOTA", "SA_BTPCOTA0000");

                cliente.Send(mensagem);
                banco.inserirXML(sTexto, "Email", "S");
            }
            catch (SmtpFailedRecipientsException ex)
            {
                for (int i = 0; i < ex.InnerExceptions.Length; i++)
                {
                    SmtpStatusCode status = ex.InnerExceptions[i].StatusCode;
                    if (status == SmtpStatusCode.MailboxBusy || status == SmtpStatusCode.MailboxUnavailable) {
                        //Inserir o log na tabela  
                        banco.inserirXML("Delivery failed - retrying in 5 seconds.", "E-mail", "N");
                        gerarLog(ex);
                        System.Threading.Thread.Sleep(5000);
                        cliente.Send(mensagem);
                    }
                    else {
                        gerarLog(ex);
                        //Inserir o log na tabela  
                        banco.inserirXML("Failed to deliver message to " + ex.InnerExceptions[i].FailedRecipient, "E-mail", "N");
                    }
                }
            }
            catch (SmtpException ex)
            {
                //Inserir o log na tabela  
                banco.inserirXML("SmtpException caught!" + ex.ToString(), "E-mail", "N");
                gerarLog(ex);
            }
            catch (Exception ex)
            {
                //Inserir o log na tabela  
                banco.inserirXML("Exception caught in RetryIfBusy(): " + ex.ToString(), "E-mail", "N");
                gerarLog(ex);
            }
        }

        /// <summary>
        /// Método utilizado para verificar se o dia informado é feriado.
        /// </summary>
        /// <param name="dt"></param>
        /// <returns></returns>
        static private bool IsHoliday(DateTime dt)
        {
            foreach (Holiday_Get hol in holidays) 
            {
                if (dt == hol.Date && hol.Holiday == "X")
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Método utilizado para verificar se o dia é útil.
        /// Transformá-lo em uma consulta RFC STANDARD DATE_CHECK_WORKINGDAY para verificar se é dia útil.
        /// </summary>
        /// <param name="DiaMes"></param>
        /// <returns></returns>
        static private bool VerificaDiaUtil(DateTime DiaMes)
        {
            if (DiaMes.DayOfWeek == DayOfWeek.Saturday || DiaMes.DayOfWeek == DayOfWeek.Sunday || IsHoliday(DiaMes))
                return false;
            return true;
        }
        
        /// <summary>
        /// This method will check a url to see that it does not return server or protocol errors
        /// </summary>
        /// <param name="url"></param>
        /// <returns></returns>
        static public bool UrlIsValid(string url)
        {
            try
            {
                WebProxy proxy = new WebProxy("inet-rj.petrobras.com.br", 8080);
                proxy.Credentials = new NetworkCredential("SA_BTPCOTA", "SA_BTPCOTA0000");

                HttpWebRequest request = HttpWebRequest.Create(url) as HttpWebRequest;
                request.Proxy = proxy; //set the proxy with the credentials
                request.Timeout = 5000; //set the timeout to 5 seconds to keep the user from waiting too long for the page to load
                request.Method = "HEAD"; //Get only the header information -- no need to download any content

                HttpWebResponse response = request.GetResponse() as HttpWebResponse;

                int statusCode = (int)response.StatusCode;
                if (statusCode >= 100 && statusCode < 400) //Good requests
                {
                    return true;
                }
                else if (statusCode >= 500 && statusCode <= 510) //Server Errors
                {
                    //Inserir o log na tabela e enviar e-mail com o texto: "O servidor remoto possui um erro interno. Url não é válida: " + url;
                    banco.inserirXML("O servidor remoto possui um erro interno. Url não é válida!", url, "N");
                    enviarEMAIL("O servidor remoto possui um erro interno. Url não é válida!" + url);
                    return false;
                }
            }
            catch (WebException ex)
            {
                if (ex.Status == WebExceptionStatus.ProtocolError) //400 errors
                {
                    //Inserir o log na tabela e enviar e-mail
                    banco.inserirXML("Arquivo não encontrato na URL!", url, "N");
                    enviarEMAIL("Arquivo não encontrato na URL!" + url);
                    gerarLog(ex);
                    return false;
                }
                else 
                {
                    gerarLog(ex);
                }
            }
            catch (Exception ex) //Others generics errors
            {
                //Inserir o log na tabela e enviar e-mail
                banco.inserirXML("Erro genérico!", url, "N");
                gerarLog(ex);
                return false;
            }
            return false;
        }
        #endregion

        #region MÉTODOS DA API 32bits OU 64bits para verificar conectividade com a Internet
        //Método da API 32bits/64bits.
        [DllImport("wininet.dll")]
        private extern static Boolean InternetGetConnectedState(out int Description, int ReservedValue);

        /// <summary>
        /// Método utilizado para verificar se o usuário está conectado à Internet.
        /// </summary>
        /// <returns></returns>
        public static Boolean IsConnected()
        {
            int Description;
            return InternetGetConnectedState(out Description, 0);
        }
        #endregion

        #region MÉTODOS QUE UTILIZA O "MIDDLEWARE SAP CONNECTOR"
        //Executa uma RFC para buscar a lista de feriados no SAP
        //Realiza a consulta na função RFC STANDARD HOLIDAY_GET() do SAP.
        static private void obterFeriados(RfcDestination prd)
        {
            try
            {
                RfcRepository repo = prd.Repository;
                IRfcFunction companyBapi = repo.CreateFunction("HOLIDAY_GET");

                companyBapi.SetValue("HOLIDAY_CALENDAR", "BR");
                companyBapi.SetValue("DATE_FROM", Convert.ToDateTime(DateTime.Now.Date.Year + "-01-01"));
                companyBapi.SetValue("DATE_TO", Convert.ToDateTime(DateTime.Now.Date.Year + "-12-31"));
                companyBapi.Invoke(prd);

                List<IRfcStructure> irc = new List<IRfcStructure>();
                IRfcTable detail = companyBapi["HOLIDAYS"].GetTable();
                foreach (IRfcStructure ir in detail)
                {
                    holidays.Add(new Holiday_Get(Convert.ToDateTime(ir.GetValue("DATE")), ir.GetValue("FREEDAY").ToString(),
                                                 ir.GetValue("HOLIDAY").ToString(), ir.GetValue("HOLIDAY_ID").ToString(),
                                                 ir.GetValue("TXT_SHORT").ToString(), ir.GetValue("TXT_LONG").ToString()));
                }
            }
            catch (RfcBaseException ex)
            {
                gerarLog(ex);
                throw ex; //lança a exceção para o método chamador.
            }
        }

        /// <summary>
        /// Método utilizado para gravar as cotações no SAP
        /// </summary>
        static private void gravarCotacoes(RfcDestination prd)
        {
            try
            {
                RfcRepository repo = prd.Repository;
                IRfcFunction companyBapi = repo.CreateFunction("Z_FI_CARREGAR_MOEDAS");

                IRfcTable So_REGARQ = companyBapi.GetTable("TI_REG_ARQ");
                IRfcTable So_LOGMOEDA = companyBapi.GetTable("LOG_MOEDAS");

                //Declaro o StreamReader para o caminho onde se encontra o arquivo 
                StreamReader rd = new StreamReader(@"c:\\arquivos_cotacao\\" + arquivo);
                string linha = null;
                //Declaro um array do tipo string que será utilizado para adicionar o conteudo da linha separado 
                string[] linhaseparada = null;

                //Iterar para ler o conteudo da linha e adiciono os valores na tabela TI_REG_ARQ
                while ((linha = rd.ReadLine()) != null)
                {
                    //com o split adiciono a string 'quebrada' dentro do array 
                    linhaseparada = linha.Split(';');
                    //Create new MATNRSELECTION row
                    So_REGARQ.Append();

                    //Populate current TI_REG_ARQ row with data from list
                    So_REGARQ.SetValue("DATA_COT", linhaseparada.GetValue(0).ToString());
                    So_REGARQ.SetValue("COD_MOEDA", linhaseparada.GetValue(1).ToString());
                    So_REGARQ.SetValue("TIPO", linhaseparada.GetValue(2).ToString());
                    So_REGARQ.SetValue("MOEDA", linhaseparada.GetValue(3).ToString());
                    So_REGARQ.SetValue("TX_COMP", linhaseparada.GetValue(4).ToString());
                    So_REGARQ.SetValue("TX_VEND", linhaseparada.GetValue(5).ToString());
                    So_REGARQ.SetValue("PAR_COMPRA", linhaseparada.GetValue(6).ToString());
                    So_REGARQ.SetValue("PAR_VENDA", linhaseparada.GetValue(7).ToString());
                }
                rd.Close();

                //Call BAPI on SAP system
                companyBapi.Invoke(prd);

                if (So_LOGMOEDA.GetValue(0).ToString() == "Registro gravado")
                {
                    enviarEMAIL("Carga de cotações de moedas realizada com sucesso em: "
                                + DateTime.Now.ToShortDateString() + " as " + DateTime.Now.ToShortTimeString());
                }
            }
            catch (IOException ex)
            {
                banco.inserirXML(ex.StackTrace, "Processo em uso", "N");
                enviarEMAIL("Aguardar a finalização da carga dos dados... tentando novamente em 5 segundos...");
                gerarLog(ex);
                Thread.Sleep(5000);
            }
            catch (RfcBaseException ex)
            {
                banco.inserirXML("Erro na Z_FI_CARREGAR_MOEDAS", ex.Message.ToString().Trim(), "N");
                enviarEMAIL("Erro na Z_FI_CARREGAR_MOEDAS");
                gerarLog(ex);
                throw ex;
            }
        }
        #endregion

        #region LOG DA APLICACAO
        public static void gerarLog(Exception ex)
        {
            using (FileStream fs = new FileStream("c:\\arquivos_cotacao\\BTCM.log", FileMode.Append))
            {
                using (StreamWriter sw = new StreamWriter(fs))
                {
                    sw.AutoFlush = true;
                    sw.WriteLine("DATE: " + System.DateTime.Now + "\nMENSAGEM: " + ex.Message + "\nTARGETSITE: " + ex.TargetSite + "\nSTACKTRACE: " + ex.StackTrace + "\nSOURCE: " + ex.Source + "\nINNEREXCEPTION: " + ex.InnerException + "\nMAIS INFORMAÇÕES: " + ex.Data.ToString());
                    sw.WriteLine("");
                    sw.Flush();
                    sw.Close();
                }
            }
        }
        #endregion
    }
}