using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;

namespace MyAPI
{
    
        class responseToken
        {
            public string access_token { get; set; }
            public string token_type { get; set; }
            public int expires_in { get; set; }
            public string scope { get; set; }
            public string node { get; set; }
            public string jti { get; set; }

        }

        public class ResGetSignBlock
        {
            public string signBlock { get; set; }
        }

        public class ResHeader
        {
            public string rtnCode { get; set; }
            public string rtnMsg { get; set; }
        }

        public class SignBlock
        {
            public ResHeader ResHeader { get; set; }
            public ResGetSignBlock Res_getSignBlock { get; set; }
        }
        public class apiResponse
        {
            public string Code { get; set; }
            public string Message { get; set; }
            public string Data { get; set; }
        }
        public class JsRECDETAIL
    {
            public string DSPH_CAUSE { get; set; }
            public string ADM_DISTRICT { get; set; }
            public string MILS { get; set; }
            public string PASSENGERS { get; set; }
            public string ATU_USER { get; set; }
        }
    public class jsREC
        {
            public string WRITE_TYPE { get; set; }
            public string LICENSE { get; set; }
            public string VD_NO { get; set; }        
            public string DEPNAME { get; set; }
            public string USED_DEPNAME { get; set; }
            public string ATTRIBUTE { get; set; }
            public string DAY_STR { get; set; }
            public string TIME_STR { get; set; }
            public string DAY_END { get; set; }
            public string TIME_END { get; set; }
            public string CAUSE { get; set; }
            public string MEMB_NAME { get; set; }
            public string DISTINATION { get; set; }
            public string MILS_STR { get; set; }
            public string MILS_END { get; set; }
            public string MEMO { get; set; }
            public string OUT_CITY { get; set; }
            public string OC_LOCATION { get; set; }
            public string MOD_USERNAME { get; set; }
            public string MOD_DEPNAME { get; set; }
            public string jsREC_DETAIL { get; set; }
    }


    public class MaintainRecordjsREC
    {
        public string WRITE_TYPE { get; set; }        
        public string VD_NO { get; set; }
        public string DEPOUID { get; set; }
        public string DEPNAME { get; set; }
        public string LICENSE { get; set; }
        public string SDATE { get; set; }
        public string VENDOR { get; set; }
        public string ODOMETER { get; set; }
        public string CAUSE { get; set; }
        public string MOD_USERNAME { get; set; }
        public string MOD_DEPNAME { get; set; }
        public string jsREC_DETAIL { get; set; }
    }





}
