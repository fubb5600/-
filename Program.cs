using System;
using System.Collections.Generic;
using System.Data;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using MyAPI;
using System.Security.Cryptography;
using System.Xml;
using System.IO;
using System.Web;
using Newtonsoft.Json;
using System.Text.RegularExpressions;
using NLog;
using NLog.Config;
using NLog.Targets;
using System.Threading.Tasks;
using System.Configuration;
using System.Threading;

namespace MaintainRecord
{
    class Program
    {
        public static string access_token;
        public static string signBlock;
        public static string getTokenUrl = ConfigurationManager.AppSettings.Get("getTokenUrl");
        public static string getSignBlockUrl = ConfigurationManager.AppSettings.Get("getSignBlockUrl");
        public static string authKey = ConfigurationManager.AppSettings.Get("authKey");
        public static string apiBaseUrl = ConfigurationManager.AppSettings.Get("apiUrl");
        public static string username = ConfigurationManager.AppSettings.Get("username");
        public static string password = ConfigurationManager.AppSettings.Get("password");
        public static string DEPNAME = ConfigurationManager.AppSettings.Get("DEPNAME");//機關名稱
        public static int idletime = Convert.ToInt32(ConfigurationManager.AppSettings.Get("idletime"));
        public static string batchSize = ConfigurationManager.AppSettings.Get("batchSize");


        public static Logger logger = LogManager.GetCurrentClassLogger();

        public static HttpClient httpClient;
        static void Main(string[] args)
        {
            logger.Trace("Info:" + "開啟程式");           
            httpClient = HttpClientFactory.Create();
            if (getToken() && getSignBlock())
            {                
                MaintainRecord.WriteMaintainRecordAPI();
            }
        }        

        public static bool getToken()
        {
            responseToken responsetoken;
            using (HttpClient httpClient = new HttpClient())
            {
                try
                {
                    logger.Trace("Info:" + "取得Token,getTokenUrl:" + getTokenUrl);                   
                    var byteArray = Encoding.ASCII.GetBytes(username + ":" + password);
                    httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(byteArray));
                    var formData = new FormUrlEncodedContent(new[] {
                            new KeyValuePair<string, string>("grant_type", "client_credentials")
                        });

                    HttpResponseMessage response = httpClient.PostAsync(getTokenUrl, formData).Result;
                    #region 處理呼叫完成 Web API 之後的回報結果
                    if (response != null)
                    {
                        if (response.IsSuccessStatusCode == true)
                        {
                            // 取得呼叫完成 API 後的回報內容
                            string responseBody = response.Content.ReadAsStringAsync().Result;
                            responsetoken = System.Text.Json.JsonSerializer.Deserialize<responseToken>(responseBody);
                            access_token = responsetoken.access_token;
                            logger.Trace("Info:" + "access_token " + access_token);                           
                            return true;
                        }
                        else
                        {
                            logger.Trace("Error:" + "無法取得 access_token:" + getTokenUrl);                           
                            return false;
                        }
                    }
                    else
                    {
                        logger.Trace("Error:" + "無法存取 " + getTokenUrl);                       
                        return false;
                    }
                    #endregion
                }
                catch (HttpRequestException e)
                {                   
                    logger.Trace("Error:" + e.Message);
                    Thread.Sleep(idletime);
                    return false;
                }
            }

        }

        public static bool getSignBlock()
        {
            SignBlock signblock;

            using (HttpClient httpClient = new HttpClient())
            {
                try
                {
                    logger.Trace("Info:" + "取得SignBlock,getSignBlockUrl:" + getSignBlockUrl);
                    httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", access_token);
                    HttpResponseMessage response = httpClient.GetAsync(getSignBlockUrl).Result;
                    #region 處理呼叫完成 Web API 之後的回報結果
                    if (response != null)
                    {
                        if (response.IsSuccessStatusCode == true)
                        {
                            // 取得呼叫完成 API 後的回報內容
                            string responseBody = response.Content.ReadAsStringAsync().Result;
                            signblock = System.Text.Json.JsonSerializer.Deserialize<SignBlock>(responseBody);

                            signBlock = signblock.Res_getSignBlock.signBlock;
                            logger.Trace("Info:" + "signBlock " + signBlock);
                            return true;
                        }
                        else
                        {
                            logger.Trace("Error:" + "無法取得 signBlock:" + getSignBlockUrl);
                            return false;
                        }
                    }
                    else
                    {
                        logger.Trace("Error:" + "無法存取 " + getSignBlockUrl);
                        return false;
                    }
                    #endregion
                }
                catch (HttpRequestException e)
                {
                    logger.Trace("Error:" + e.Message);
                    return false;
                }
            }
        }

        
        public static string carAttribute(string Attribute)
        {
            switch (Attribute)
            {
                case "A1":
                    return "A1:特種汽車";
                    break;
                case "A2":
                    return "A2:特業汽車";
                    break;
                case "A3":
                    return "A3:業務汽車";
                    break;
                case "A4":
                    return "A4:公務汽車";
                    break;
                case "A5":
                    return "A5:專用車";
                    break;
                case "B1":
                    return "B1:特種機車";
                    break;
                case "B2":
                    return "B2:特業機車";
                    break;
                case "B3":
                    return "B3:業務機車";
                    break;
                case "B4":
                    return "B4:公務機車";
                    break;
                case "C1":
                    return " C1: 拖車";
                    break;
                case "C2":
                    return "C2:行駛道路之動力機械";
                    break;
                default:
                    return "C3:其他";
                    break;
            }
        }
        
        //查詢a_sysparam_data參數
        public static string getSYSParam(string param_type, string param_id)
        {
            string response = "";
            try
            {
                StringBuilder sb = new StringBuilder();
                string[] obj = param_id.Split(",");
                for (int i = 0; i < obj.Length; i++)
                {
                    MSSqlDB.dtParameter.Clear();
                    MSSqlDB.dtParameter.Add("param_type", param_type);
                    MSSqlDB.dtParameter.Add("param_id", obj[i]);
                    string sql = "Select id_name from a_sysparam_data where param_type =@param_type  and param_id =@param_id ";
                    DataTable dt = MSSqlDB.GetDataTable(sql, "a_sysparam_data");
                    foreach (DataRow row in dt.Rows)
                    {
                        sb.Append(row["id_name"].ToString() + ",");
                    }
                }
                if (sb.Length > 0)
                {
                    response = sb.ToString();
                    response = response.Remove(response.Length - 1, 1);
                }
            }
            catch (Exception ex)
            {
                logger.Trace("Error:" + ex.Message);
            }
            return response;            
        }
        //處理平臺回傳json
        public static apiResponse responseMsg(string responseBody)
        {
            XmlDocument responsedoc = new XmlDocument();
            responsedoc.LoadXml(responseBody);
            string nospecialchar = noSpecialChar(responsedoc.InnerText.ToString());

            logger.Trace("Trace:" + nospecialchar);
            apiResponse apiresponse = JsonConvert.DeserializeObject<apiResponse>(nospecialchar);
            return apiresponse;
        }
        //過濾掉平臺回傳json中的特殊字元
        public static string noSpecialChar(string inputString)
        {
            char[] b = inputString.ToCharArray();
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < b.Length; i++)
            {
                if (b[i].ToString() != @"") sb.Append(b[i]);
            }
            sb.Remove(0, 1);
            sb.Remove(sb.Length - 1, 1);
            return sb.ToString();
        }
        //Hex編碼
        public static string ToHex(byte[] bytes, bool upperCase)
        {
            StringBuilder result = new StringBuilder(bytes.Length * 2);
            for (int i = 0; i < bytes.Length; i++)
                result.Append(bytes[i].ToString(upperCase ? "X2" : "x2"));
            return result.ToString();
        }
        //SHA256編碼
        public static string SHA256HexHashString(string StringIn)
        {
            string hashString;
            using (var sha256 = SHA256Managed.Create())
            {
                var hash =
                sha256.ComputeHash(Encoding.Default.GetBytes(StringIn));
                hashString = ToHex(hash, false);
            }
            return hashString;
        }

        public static Logger CreateLogger(string apiname)
        {
            var config = new LoggingConfiguration();
            var fileTarget = new FileTarget
            {
                FileName = "${basedir}/logs/" + apiname + "${shortdate}.log",
                Layout = "${date:format=yyyy-MM-dd HH\\:mm\\:ss} [${uppercase:${level}}] ${message}",
            };

            config.AddRule(LogLevel.Trace, LogLevel.Fatal, fileTarget);
            var consoleTarget = new ConsoleTarget
            {
                Header = "${basedir}/logs/" + apiname + "${shortdate}.log",
                Layout = "${date:format=yyyy-MM-dd HH\\:mm\\:ss} [${uppercase:${level}}] ${message}",
            };
            config.AddRule(LogLevel.Trace, LogLevel.Fatal, consoleTarget);
            LogManager.Configuration = config;
            return logger;
        }

    }
}
