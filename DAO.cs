using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Data;
using System.Data.SqlClient;
using System.Xml;

namespace BTCM_SAP
{
    class DAO
    {
        /// <summary>
        /// Método utilizado para inserir os LOGs no arquivo XML existente, caso exista.
        /// </summary>
        /// <param name="Evento"></param>
        /// <param name="Objeto"></param>
        /// <param name="Situacao"></param>
        /// <returns></returns>
        public void inserirXML(String pEvento, String pObjeto, String pSituacao) 
        {
            string path = "C:\\arquivos_cotacao\\LOG.xml";
            XmlDocument doc = new XmlDocument();
            if (!System.IO.File.Exists(path))
            {
                //Create neccessary nodes
                XmlDeclaration declaration = doc.CreateXmlDeclaration("1.0", "UTF-8", "yes");
                XmlComment comment = doc.CreateComment("This is an XML Generated File");
                doc.AppendChild(declaration);
                doc.AppendChild(comment);
                doc.AppendChild(doc.CreateElement("Root"));
            }
            else //If there is already a file
            {
                //Load the XML File
                doc.Load(path);
            }

            //Get the root element
            XmlElement root = doc.DocumentElement;

            XmlElement Subroot = doc.CreateElement("data");
            XmlElement Evento = doc.CreateElement("Evento");
            XmlElement Objeto = doc.CreateElement("Objeto");
            XmlElement Situacao = doc.CreateElement("Situacao");
            XmlElement dataHora = doc.CreateElement("DataHora");
            
            Evento.InnerText = pEvento;
            Objeto.InnerText = pObjeto;
            Situacao.InnerText = pSituacao;
            dataHora.InnerText = System.DateTime.Now.ToString();

            Subroot.AppendChild(Evento);
            Subroot.AppendChild(Objeto);
            Subroot.AppendChild(Situacao);
            Subroot.AppendChild(dataHora);
            
            root.AppendChild(Subroot);
            doc.AppendChild(root);

            //Save the document
            doc.Save(path);
        }

        /// <summary>
        /// Método utilizado para consulta de LOGs na tabela
        /// </summary>
        /// <param name="stSQL"></param>
        /// <returns></returns>
        public Boolean consultaLOG(String vIdentificacao, String vEmpresa, String strDataInicial, String strDataFinal)
        {
            //if (System.IO.File.Exists("LOG.xml"))
            //{
            //    System.Xml.Linq.XElement xml = System.Xml.Linq.XElement.Load("LogExecucao.xml");
            //    foreach (System.Xml.Linq.XElement X in xml.Elements())
            //    {
            //        if (X.Element("Empresa").Value == vEmpresa &&
            //            X.Element("Identificacao").Value == vIdentificacao &&
            //            X.Element("DataInicial").Value == strDataInicial &&
            //            X.Element("DataFinal").Value == strDataFinal)
            //        {
            //            return true;
            //        }
            //    }
            //}
            return false;
        }
    }
}
