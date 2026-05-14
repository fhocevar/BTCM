using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BTCM_SAP
{
    public class Holiday_Get
    {
        //Metadata: {STRUCTURE ISCAL_DAY{DATE:DATE, FREEDAY:CHAR1, HOLIDAY:CHAR1, HOLIDAY_ID:CHAR3, TXT_SHORT:CHAR10, TXT_LONG:CHAR30}}
        //sample Values: FIELD DATE=2014-01-01 FIELD FREEDAY= FIELD HOLIDAY=X FIELD HOLIDAY_ID=006 FIELD TXT_SHORT=Ano Novo FIELD TXT_LONG=Ano Novo-Brasil
        private DateTime _date;
        private String _freeday;
        private String _holiday;
        private String _holidayID;
        private String _txt_short;
        private String _txt_long;

        public DateTime Date
        {
            get { return _date; }
            set { _date = value; }
        }
        public String Freeday
        {
            get { return _freeday; }
            set { if (_freeday.Equals("")) { _freeday = "N"; } else { _freeday = value; } }
        }
        public String Holiday
        {
            get { return _holiday; }
            set { if (_holiday.Equals("X")) { _freeday = "X"; } else { _freeday = value; } }
        }
        public String HolidayID
        {
            get { return _holidayID; }
            set { _holidayID = value; }
        }
        public String Txt_short
        {
            get { return _txt_short; }
            set { _txt_short = value; }
        }
        public String Txt_long
        {
            get { return _txt_long; }
            set { _txt_long = value; }
        }

        //Constructor customizado
        public Holiday_Get(DateTime _date, String _freeday, String _holiday, String _holidayID, String _txt_short, String _txt_long)
        {
            this._date = _date;
            this._freeday = _freeday;
            this._holiday = _holiday;
            this._holidayID = _holidayID;
            this._txt_short = _txt_short;
            this._txt_long = _txt_long;
        }
    }
}
