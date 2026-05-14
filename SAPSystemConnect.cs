using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using SAP.Middleware.Connector; //Importar o conector SAP .NET 3.0

//Classe extendida da sapcno.dll. Precisa ser extendida extamente como está.
//O que pode ser alterada é quantidade de ambientes diferentes que vc desejar.
//No meu caso, só implementei 1 ambiente dentro do IF
public class SAPSystemConnect : IDestinationConfiguration
{
    public RfcConfigParameters GetParameters(string destinationName)
    {
        //Detalhes da conexão do SAP como servidor, usuário, senha, host, etc.
        //Neste caso, todas as informações serão parametrizadas no webconfig
        //para ajudar na hora de migrar de um ambiente para outro.
        RfcConfigParameters parms = new RfcConfigParameters();
        if ("DEV".Equals(destinationName))
        {
            //-----PRODUÇÃO
            parms.Add(RfcConfigParameters.AppServerHost, "s6000db35.petrobras.biz");
            parms.Add(RfcConfigParameters.SystemID, "F04");
            parms.Add(RfcConfigParameters.SystemNumber, "03");
            parms.Add(RfcConfigParameters.User, "SA_BTPCOTA");
            parms.Add(RfcConfigParameters.Password, "BTCMztaxas1");
            parms.Add(RfcConfigParameters.Client, "400");
            parms.Add(RfcConfigParameters.Language, "PT");
            parms.Add(RfcConfigParameters.PoolSize, "5");

            ////-----HOMOLOGAÇÂO
            //parms.Add(RfcConfigParameters.AppServerHost, "s602das132.petrobras.biz");
            ////parms.Add(RfcConfigParameters.AppServerHost, "s602das83.petrobras.biz");
            //parms.Add(RfcConfigParameters.SystemID, "F02");
            ////parms.Add(RfcConfigParameters.SystemID, "F01");
            //parms.Add(RfcConfigParameters.SystemNumber, "00");
            //parms.Add(RfcConfigParameters.User, "SA_BTPCOTA");
            //parms.Add(RfcConfigParameters.Password, "ztaxas");
            //parms.Add(RfcConfigParameters.Client, "400");
            //parms.Add(RfcConfigParameters.Language, "PT");
            //parms.Add(RfcConfigParameters.PoolSize, "5");
            ////parms.Add(RfcConfigParameters.MaxPoolSize, "10");
            ////parms.Add(RfcConfigParameters.IdleTimeout, "000");
        }
        return parms;
    }

    public bool ChangeEventsSupported()
    {
        //throw new NotImplementedException();
        return false;
    }

    public event RfcDestinationManager.ConfigurationChangeHandler ConfigurationChanged;
}