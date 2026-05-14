using System;
using System.Collections.Generic;
using System.ComponentModel;

using System.Drawing;
using System.Linq;
using System.Text;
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

namespace BTCM_SAP
{
    public partial class Form1 : Form
    {
        //Lista pública de feriados obtidos no SAP ECC 6.0
        public List<Holiday_Get> holidays = new List<Holiday_Get>();

        DAO banco = new DAO();
        
        public Form1()
        {
            InitializeComponent();
        }

        #region MÉTODOS DA API 32bits OU 64bits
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

        private void Form1_Load(object sender, EventArgs e)
        {
            //try
            //{
            //    //Se a conexão não lançar uma exceção, você vai saber que a conexão foi estabelecida.
            //    //Se houver um problema com a conexão, a classe irá lançar uma exceção apropriada.
            //    SAPSystemConnect c = new SAPSystemConnect();
            //    RfcDestinationManager.RegisterDestinationConfiguration(c);
            //    RfcDestination rfcDest = null;
            //    rfcDest = RfcDestinationManager.GetDestination("DEV");

            //    //RfcSessionManager.BeginContext(rfcDest);

            //    //To initialize the connection and ping SAP, you need this command
            //    //rfcDest.Ping();

            //    listBox1.Items.Add("\nAttributes (SAP logon):");
            //    this.AttributesToString(rfcDest.SystemAttributes);

            //    //Executar a chamada de uma RFC
            //    this.executaRFC(rfcDest);

            //    //RfcSessionManager.EndContext(rfcDest);
            //}
            //catch (RfcCommunicationException)
            //{
            //    //Inserir o log na tabela e enviar e-mail com o texto: "Falha na Comunicação SAP!"
            //    //banco.inserirLOG("Falha na Comunicação SAP!", "RCF Call", "S");
            //    banco.inserirXML("Falha na Comunicação SAP!", "RCF Call", "S");
            //    //this.enviarEMAIL();

            //    Application.Exit();
            //}
            //catch (RfcLogonException)
            //{
            //    //Inserir o log na tabela e enviar e-mail com o texto: "Falha no Login SAP!"
            //    //banco.inserirLOG("Falha no Login SAP!", "RCF Call", "S");
            //    banco.inserirXML("Falha no Login SAP!", "RCF Call", "S");
            //    //this.enviarEMAIL();

            //    Application.Exit();
            //}
            //catch (RfcPassportException)
            //{
            //    //Inserir o log na tabela e enviar e-mail com o texto: "Falha no Acesso ao SAP!"
            //    //banco.inserirLOG("Falha no Acesso ao SAP!", "RCF Call", "S");
            //    banco.inserirXML("Falha no Acesso ao SAP!", "RCF Call", "S");
            //    //this.enviarEMAIL();

            //    Application.Exit();
            //}
            //catch (RfcFunctionNotFoundException)
            //{
            //    //Inserir o log na tabela e enviar e-mail com o texto: "RFC não encontrada no SAP!"
            //    //banco.inserirLOG("RFC não encontrada no SAP!", "RCF Call", "S");
            //    banco.inserirXML("RFC não encontrada no SAP!", "RCF Call", "S");
            //    //this.enviarEMAIL(); 

            //    Application.Exit();
            //}
            //catch (RfcServerAuthorizationException)
            //{
            //    //Inserir o log na tabela e enviar e-mail com o texto: "Acesso não autorizado ao módulo de carga automática de taxas de conversão."
            //    //banco.inserirLOG("Acesso não autorizado ao módulo de carga automática de taxas de conversão.", "RCF Call", "S");
            //    banco.inserirXML("Acesso não autorizado ao módulo de carga automática de taxas de conversão.", "RCF Call", "S");
            //    //this.enviarEMAIL(); 

            //    Application.Exit();
            //}
        }
        
        //Executa uma RFC para buscar a lista de feriados no SAP
        //Realiza a consulta na função RFC STANDARD HOLIDAY_GET() do SAP.
        public void executaRFC(RfcDestination prd)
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
                    this.holidays.Add(new Holiday_Get(Convert.ToDateTime(ir.GetValue("DATE")), ir.GetValue("FREEDAY").ToString(),
                                                      ir.GetValue("HOLIDAY").ToString(), ir.GetValue("HOLIDAY_ID").ToString(),
                                                      ir.GetValue("TXT_SHORT").ToString(), ir.GetValue("TXT_LONG").ToString()));
                }
                prd = null;
                repo = null;
            }
            catch (RfcBaseException ex)
            {
                throw ex; //lança a exceção para o método chamador.
            }
        }

        /// <summary>
        /// Método utilizado para verificar se o dia informado é feriado.
        /// </summary>
        /// <param name="dt"></param>
        /// <returns></returns>
        private bool IsHoliday(DateTime dt)
        {
            foreach (Holiday_Get hol in holidays)
            {
                if (dt == hol.Date && hol.Holiday == "X") {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Método temporário para verificar dia útil.
        /// Transformá-lo em uma consulta RFC STANDARD DATE_CHECK_WORKINGDAY para verificar se é dia útil.
        /// </summary>
        /// <param name="DiaMes"></param>
        /// <returns></returns>
        private bool VerificaDiaUtil(DateTime DiaMes)
        {
            if (DiaMes.DayOfWeek == DayOfWeek.Saturday || DiaMes.DayOfWeek == DayOfWeek.Sunday || this.IsHoliday(DiaMes))
                return false;
            return true;
        }
        
        private void AttributesToString(RfcSystemAttributes attr)
        {
            listBox1.Items.Add("Destination:" + attr.Destination);
            listBox1.Items.Add("Host Name: " + attr.HostName);
            listBox1.Items.Add("User: " + attr.User);
            listBox1.Items.Add("Client: " + attr.Client);
            listBox1.Items.Add("ISO Language: " + attr.ISOLanguage);
            listBox1.Items.Add("Language: " + attr.Language);
            listBox1.Items.Add("Kernel Release: " + attr.KernelRelease);
            listBox1.Items.Add("Code Page: " + attr.CodePage);
            listBox1.Items.Add("Partner Code Page: " + attr.PartnerCodePage);
            listBox1.Items.Add("Partner Host: " + attr.PartnerHost);
            listBox1.Items.Add("Partner Release: " + attr.PartnerRelease);
            listBox1.Items.Add("Partner Release Number: " + attr.PartnerReleaseNumber);
            listBox1.Items.Add("Partner Type: " + attr.PartnerType);
            listBox1.Items.Add("Release: " + attr.Release);
            listBox1.Items.Add("RFC Role: " + attr.RfcRole);
            listBox1.Items.Add("System ID: " + attr.SystemID);
            listBox1.Items.Add("System Number: " + attr.SystemNumber);
        }

        /// <summary>
        /// NOVA URL: http://www4.bcb.gov.br/pec/taxas/batch/cotacaomoedas.asp?id=txtodas
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void button2_Click(object sender, EventArgs e)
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

                    //Download do arquivo assincrono, ou seja, não bloqueia o processo principal
                    WebClient webClient = new WebClient();
                    webClient.DownloadFileCompleted += new AsyncCompletedEventHandler(FileDownloadComplete); //delegate
                    webClient.DownloadProgressChanged += new DownloadProgressChangedEventHandler(ProgressChanged); //delegate

                    DateTime dtDown = new DateTime();
                    if (DateTime.Now.Date.DayOfWeek == DayOfWeek.Monday)
                    {
                        dtDown = DateTime.Now.Date.AddDays(-3); //se o dia útil for segunda-feira, obter a data de sexta-feira para download
                    }
                    else if (DateTime.Now.Date.DayOfWeek == DayOfWeek.Tuesday || DateTime.Now.Date.DayOfWeek == DayOfWeek.Wednesday ||
                             DateTime.Now.Date.DayOfWeek == DayOfWeek.Thursday || DateTime.Now.Date.DayOfWeek == DayOfWeek.Friday)
                    {
                        dtDown = DateTime.Now.Date.AddDays(-1); //se o dia útil for terça, quarta, quinta ou sexta, obter a data do dia útil anterior anterior
                    }

                    if (VerificaDiaUtil(dtDown)) //Se o dia útil anterior não é sábado, domingo ou feriado.
                    {
                        //Montar a URL.
                        Uri url = new Uri("http://www4.bcb.gov.br/Download/fechamento/"
                                          + dtDown.ToShortDateString().Substring(6, 4)
                                          + dtDown.ToShortDateString().Substring(3, 2)
                                          + dtDown.ToShortDateString().Substring(0, 2) + ".csv");

                        //Se a URL é válida.
                        if (this.UrlIsValid(url.ToString()))
                        {
                            //Baixar o arquivo.
                            if (!File.Exists("c:\\arquivos_cotacao\\" + dtDown.ToShortDateString().Substring(6, 4)
                                             + dtDown.ToShortDateString().Substring(3, 2)
                                             + dtDown.ToShortDateString().Substring(0, 2) + ".csv"))
                            {
                                webClient.DownloadFileAsync(url, "c:\\arquivos_cotacao\\" + dtDown.ToShortDateString().Substring(6, 4)
                                                            + dtDown.ToShortDateString().Substring(3, 2)
                                                            + dtDown.ToShortDateString().Substring(0, 2) + ".csv");

                                //banco.inserirLOG("Download Completo!",
                                //                 dtDown.ToShortDateString().Substring(6, 4) +
                                //                 dtDown.ToShortDateString().Substring(3, 2) +
                                //                 dtDown.ToShortDateString().Substring(0, 2) + ".csv", "S");

                                banco.inserirXML("Download Completo!",
                                                 dtDown.ToShortDateString().Substring(6, 4) +
                                                 dtDown.ToShortDateString().Substring(3, 2) +
                                                 dtDown.ToShortDateString().Substring(0, 2) + ".csv", "S");
                            }
                            else
                            {
                                //Inserir o log na tabela e enviar e-mail com o texto: "Arquivo existente!"
                                //banco.inserirLOG("Arquivo existente!",
                                //                 dtDown.ToShortDateString().Substring(6, 4) +
                                //                 dtDown.ToShortDateString().Substring(3, 2) +
                                //                 dtDown.ToShortDateString().Substring(0, 2) + ".csv", "N");

                                banco.inserirXML("Arquivo existente!",
                                                 dtDown.ToShortDateString().Substring(6, 4) +
                                                 dtDown.ToShortDateString().Substring(3, 2) +
                                                 dtDown.ToShortDateString().Substring(0, 2) + ".csv", "N");

                                Application.Exit();
                            }
                        }
                        else
                        {
                            //Inserir o log na tabela e enviar e-mail com o texto: "URL inválida!"
                            //banco.inserirLOG("URL inválida!", "http://www4.bcb.gov.br/Download/fechamento/"
                            //                 + dtDown.ToShortDateString().Substring(6, 4)
                            //                 + dtDown.ToShortDateString().Substring(3, 2)
                            //                 + dtDown.ToShortDateString().Substring(0, 2) + ".csv", "N");

                            banco.inserirXML("URL inválida!", "http://www4.bcb.gov.br/Download/fechamento/"
                                             + dtDown.ToShortDateString().Substring(6, 4)
                                             + dtDown.ToShortDateString().Substring(3, 2)
                                             + dtDown.ToShortDateString().Substring(0, 2) + ".csv", "N");
                            
                            //this.enviarEMAIL("URL inválida!");

                            Application.Exit();
                        }
                    }
                    else
                    {
                        //Inserir o log na tabela e enviar e-mail com o texto: "Não fazer o download! Feriado ou dia não é útil!"
                        //banco.inserirLOG("Não fazer o download! Feriado ou dia não é útil!",
                        //                 dtDown.ToShortDateString().Substring(6, 4) +
                        //                 dtDown.ToShortDateString().Substring(3, 2) +
                        //                 dtDown.ToShortDateString().Substring(0, 2) + ".csv", "N");

                        banco.inserirXML("Não fazer o download! Feriado ou dia não é útil!",
                                         dtDown.ToShortDateString().Substring(6, 4) +
                                         dtDown.ToShortDateString().Substring(3, 2) +
                                         dtDown.ToShortDateString().Substring(0, 2) + ".csv", "N");

                        //this.enviarEMAIL();

                        Application.Exit();
                    }

                    //Chamar a RFC remota do SAP e aguardar o processamento do arquivo pelo sistema e a emissão do resultado do processamento, em caso de erro na carga, 
                    //Inserir o log na tabela e enviar e-mail com o texto: "Carga de cotações efetuada com sucesso!"
                    //this.enviarEMAIL();

                    //Enviar e-mail para confirmação.
                    this.enviarEMAIL("Sucesso!");

                    //Application.Exit(); //finalizar a aplicação.

                }
                else //se não há conexão com a Internet
                {
                    //Inserir o log na tabela e enviar e-mail com o texto: "Servidor sem conexão com a Internet!"
                    //banco.inserirLOG("Servidor sem conexão com a Internet!", "Internet Connection", "N");

                    banco.inserirXML("Servidor sem conexão com a Internet!", "Internet Connection", "N");

                    //this.enviarEMAIL();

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
                            listBox1.Items.Add(ex.Message);
                            break;
                        default:
                            throw ex;
                    }
                }
            }
            catch (UnauthorizedAccessException)
            {
                //Inserir o log na tabela e enviar e-mail com o texto: "Usuário não tem permissão de escrita
                //(criação da pasta ou do arquivo de cotação) no diretório C:\>"
                //this.enviarEMAIL();
                Application.Exit();

            }
            catch (Exception ex) {
                MessageBox.Show(ex.ToString(), "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// Método utilizado para exibir o fim do download.
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void FileDownloadComplete(object sender, AsyncCompletedEventArgs e)
        {
            MessageBox.Show("Download Complete!");
        }

        /// <summary>
        /// Método utlizado para exibir a progressão do download.
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void ProgressChanged(object sender, DownloadProgressChangedEventArgs e)
        {
            progressBar1.Value = e.ProgressPercentage;
        }

        /// <summary>
        /// This method will check a url to see that it does not return server or protocol errors
        /// </summary>
        /// <param name="url"></param>
        /// <returns></returns>
        public bool UrlIsValid(string url)
        {
            try
            {
                HttpWebRequest request = HttpWebRequest.Create(url) as HttpWebRequest;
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
                    //banco.inserirLOG("O servidor remoto possui um erro interno. Url não é válida!", url, "N");
                    banco.inserirXML("O servidor remoto possui um erro interno. Url não é válida!", url, "N");

                    //this.enviarEMAIL();

                    return false;
                }
            }
            catch (WebException ex)
            {
                if (ex.Status == WebExceptionStatus.ProtocolError) //400 errors
                {
                    //Inserir o log na tabela e enviar e-mail com o texto: "Status não tratado retornado pela URL: " + url + "Status: " + ex.Status;
                    //banco.inserirLOG("Status não tratado retornado pela URL!", url, "N");
                    banco.inserirXML("Status não tratado retornado pela URL!", url, "N");
                    
                    //this.enviarEMAIL();

                    return false;
                }
            }
            catch (Exception) //Others generics errors
            {
                //Inserir o log na tabela e enviar e-mail com o texto: "Status não tratado retornado pela URL: " + url + "Status: " + ex.Status;
                //banco.inserirLOG("Erro genérico!", url, "N");
                banco.inserirXML("Erro genérico!", url, "N");
                
                //this.enviarEMAIL();

                return false;
            }
            return false;
        }

        public void enviarEMAIL(string sTexto) {

            String texto;
            texto = sTexto;
            //texto = "<HTML><BODY>" + sTexto + "<br></BODY></HTML>";
            //texto += texto + "Carga de dados realizada com sucesso em: " + DateTime.Now.Date.ToShortDateString();
            //texto += texto + sTexto;
            //texto += "<br>";
            //texto += "</BODY></HTML>";

            MailMessage mensagem = new MailMessage();
            mensagem.SubjectEncoding = System.Text.Encoding.UTF8;
            mensagem.Sender = new MailAddress("sa_btpcota@petrobras.com.br");
            mensagem.From = new MailAddress("sa_btpcota@petrobras.com.br");
            mensagem.To.Add(new MailAddress("jorgedoria.tecnenge@petrobras.com.br"));
            mensagem.To.Add(new MailAddress("joicenizer.TOPSERVICE@petrobras.com.br"));
            mensagem.To.Add(new MailAddress("anafirmino@petrobras.com.br"));

            mensagem.Subject = "BTCM - COTAÇÃO DE MOEDAS";
            mensagem.Body = texto;
            mensagem.IsBodyHtml = false;
            mensagem.Priority = MailPriority.High;

            SmtpClient cliente = new SmtpClient();
            cliente.Port = 25; //587;
            cliente.Host = "smtp.petrobras.com.br"; //servidor SMTP da Petrobras para envio de e-mails ("epln01").
            cliente.EnableSsl = false;
            cliente.Credentials = new NetworkCredential("SA_BTPCOTA", "SA_BTPCOTA0000");

            try
            {
                cliente.Send(mensagem);
                MessageBox.Show("Email enviado!");
            }
            catch (SmtpFailedRecipientsException ex)
            {
                for (int i = 0; i < ex.InnerExceptions.Length; i++)
                {
                    SmtpStatusCode status = ex.InnerExceptions[i].StatusCode;
                    if (status == SmtpStatusCode.MailboxBusy ||
                        status == SmtpStatusCode.MailboxUnavailable)
                    {
                        Console.WriteLine("Delivery failed - retrying in 5 seconds.");
                        System.Threading.Thread.Sleep(5000);
                        cliente.Send(mensagem);
                    }
                    else
                    {
                        Console.WriteLine("Failed to deliver message to {0}", ex.InnerExceptions[i].FailedRecipient);
                    }
                }
            }
            catch (SmtpException ex)
            {
                Console.WriteLine("SmtpException caught!", ex.ToString());
            }
            catch (Exception ex)
            {
                Console.WriteLine("Exception caught in RetryIfBusy(): {0}", ex.ToString());
            }
        }
        
        /// <summary>
        /// Método de teste para executar a RFC de carga das cotações no SAP.
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void button3_Click(object sender, EventArgs e)
        {
            try
            {
                SAPSystemConnect c = new SAPSystemConnect();
                RfcDestinationManager.RegisterDestinationConfiguration(c);
                RfcDestination prd = null;
                prd = RfcDestinationManager.GetDestination("DEV");

                RfcRepository repo = prd.Repository;

                IRfcFunction companyBapi = repo.CreateFunction("Z_FI_CARREGAR_MOEDAS");

                IRfcTable So_REGARQ = companyBapi.GetTable("TI_REG_ARQ");

                IRfcTable So_LOGMOEDA = companyBapi.GetTable("LOG_MOEDAS");

                //Declaro o StreamReader para o caminho onde se encontra o arquivo 
                StreamReader rd = new StreamReader(@"C:\arquivos_cotacao\20150323.csv");
                string linha = null;
                //Declaro um array do tipo string que será utilizado para adicionar o conteudo da linha separado 
                string[] linhaseparada = null;
                
                //Realizo o while para ler o conteudo da linha e adiciono os valores na tabela TI_REG_ARQ
                while ((linha = rd.ReadLine()) != null)
                {
                    //com o split adiciono a string 'quebrada' dentro do array 
                    linhaseparada = linha.Split(';');
                    //aqui incluo o método necessário para continuar o trabalho 
                    listBox1.Items.Add(linhaseparada.GetValue(0).ToString() + " | " +
                                       linhaseparada.GetValue(1).ToString() + " | " +
                                       linhaseparada.GetValue(2).ToString() + " | " +
                                       linhaseparada.GetValue(3).ToString() + " | " +
                                       linhaseparada.GetValue(4).ToString() + " | " +
                                       linhaseparada.GetValue(5).ToString() + " | " +
                                       linhaseparada.GetValue(6).ToString() + " | " +
                                       linhaseparada.GetValue(7).ToString());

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

                if (So_LOGMOEDA.GetValue(0).ToString() == "Registro gravado") {
                    prd = null;
                    repo = null;
                    MessageBox.Show("Carga de cotações realizada com sucesso!");
                }
            }
            catch (RfcBaseException ex)
            {
                banco.inserirXML("Erro na Z_FI_CARREGAR_MOEDAS", ex.Message.ToString().Trim(), "N");
                //throw; //lança a exceção para o método chamador.
            }

            //Application.Exit();
        }

        private void button4_Click(object sender, EventArgs e)
        {
            this.enviarEMAIL("Teste de E-Mail");
        }
    }
}