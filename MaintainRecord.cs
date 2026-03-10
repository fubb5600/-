using MyAPI;
using Newtonsoft.Json;
using NLog;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Xml;

namespace MaintainRecord
{
    class MaintainRecord
    {
        public static Logger logger = Program.logger;
        static string access_token = Program.access_token;
        static string signBlock = Program.signBlock;
        static string batchSize = Program.batchSize;
        static string authKey = Program.authKey;
        static HttpClient httpClient = Program.httpClient;
        static int idletime = Program.idletime;
        static string DEPNAME = Program.DEPNAME;

        #region 處理呼叫完成 Web API 之後的回報結果
        public static void WriteMaintainRecordAPI()
        {
            Task.Run(function: async () =>
            {
                if (access_token.Length > 0 && signBlock.Length > 0)
                {
                    Program.CreateLogger("WriteMaintainRecord");
                    string batch = "";

                    if (batchSize != "") { batch = " top " + batchSize; };
                    string sql = "SELECT " + batch + " b.car_no AS LICENSE, b.dep_no, a.repair_id,convert(varchar,  a.finish_date, 120) as finish_date , a.repair_vender AS VENDOR, " +
                    "c.mileage AS ODOMETER, a.update_user,a.budget_area ,a.WriteDriveRecord, a.OPStatus, a.repair_id" +
                    " FROM dbo.c_car_mst AS b INNER JOIN dbo.f_repair_mst AS a ON b.car_id = a.car_id INNER JOIN dbo.f_notify_mst AS c ON a.work_no = c.work_no " +
                    " where a.OPStatus in(0,1,-1) and a.finish_date is not null Order by  finish_date desc ";

                    //增加 OPStatus 為2，傳過無必要欄位資料，避免再重傳
                    try
                    {
                        logger.Trace("Info:" + "開啟資料庫 " + ConfigurationManager.ConnectionStrings["TDOS"].ToString());
                        DataTable dt = MSSqlDB.GetDataTable(sql, "WriteMaintainRecord");
                        if (dt is null)
                        {
                            logger.Trace("Info:" + "無資料");
                        }
                        else
                        {
                            DataRowCollection rows = dt.Rows;
                            logger.Trace("Info:" + "共有" + rows.Count.ToString() + "筆");
                            for (int i = 0; i < rows.Count; i++)
                            {
                                Thread.Sleep(idletime);//暫停1秒後上傳
                                DataRow row = rows[i];
                                switch (row["OPStatus"])
                                {
                                    case -1://刪除此筆                                    
                                        logger.Trace("Info:" + "刪除 repair_id:" + row["repair_id"].ToString());
                                        await DeleteMaintainRecord(row);
                                        break;
                                    case 1://更新此筆                                    
                                        logger.Trace("Info:" + "更新 repair_id:" + row["repair_id"].ToString());
                                        await WriteMaintainRecord(row, "U");
                                        break;
                                    default://預設為新增
                                        logger.Trace("Info:" + "新增 repair_id:" + row["repair_id"].ToString());
                                        await WriteMaintainRecord(row, "A");
                                        break;
                                }
                            }
                        }
                    }

                    catch (Exception e)
                    {
                        logger.Trace("Error:" + e.Message);
                    }

                }
                else
                {
                    logger.Trace("Error:" + "無法同時取得 access_token 、signBlock");
                    Thread.Sleep(idletime);
                }

                logger.Trace("Trace:" + "結束程式");

            }).Wait();
        }
        static async Task WriteMaintainRecord(DataRow row, string write_type)
        {
            string apiUrl = Program.apiBaseUrl + "op=WriteMaintainRecord";

            try
            {
                ServicePointManager.ServerCertificateValidationCallback = delegate { return true; };
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;//強制TLS 1.2
                httpClient.DefaultRequestHeaders.Clear();
                httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", access_token);
                httpClient.DefaultRequestHeaders.ConnectionClose = true;

                string work_start = row["finish_date"].ToString();
                string[] finish_date = work_start.Split(" ");

                string VD_NO = "";
                if (write_type == "U")
                {
                    VD_NO = row["WriteDriveRecord"].ToString();
                }

                string sCAUSE = getCause(row["repair_id"].ToString());
                MaintainRecordjsREC jsrec = new MaintainRecordjsREC()
                {
                    WRITE_TYPE = write_type,//A=新增, U = 修改
                    VD_NO = VD_NO,//當WRITE_TYPE=U時，單號必填
                    DEPOUID = "379150000I",//機關代碼
                    LICENSE = row["LICENSE"].ToString(),// "ABC-123",
                    DEPNAME = DEPNAME,//"環保局",
                    SDATE = finish_date[0].ToString().Replace("-", ""),//,
                    VENDOR = row["VENDOR"].ToString(),//維養廠商,                        
                    ODOMETER = row["ODOMETER"].ToString(),//本次維養里程,                        
                    CAUSE = sCAUSE,//維養事由,
                    MOD_USERNAME = row["update_user"].ToString(),//修改人員,
                    MOD_DEPNAME = DEPNAME// sMOD_DEPNAME,//MOD_DEPNAME,//"環保局",                       
                    
                };
                
                string sjsrec_detail = "";                
                sjsrec_detail = GetMaintainRecordJsRECDETAIL(row["repair_id"].ToString(), row["budget_area"].ToString()) ;
                jsrec.jsREC_DETAIL = sjsrec_detail;//維養記錄明細

                string strjsrec = JsonConvert.SerializeObject(jsrec, Newtonsoft.Json.Formatting.None);
               
                string soap = @"<soap:Envelope xmlns:soap=""http://www.w3.org/2003/05/soap-envelope"" xmlns:tem=""http://tempuri.org/""><soap:Header/><soap:Body><tem:WriteMaintainRecord>" +
                    "<tem:jsREC>[" + strjsrec + "]" + "</tem:jsREC><tem:authKey>" + authKey + "</tem:authKey></tem:WriteMaintainRecord></soap:Body></soap:Envelope>";

                logger.Trace("Trace:" + soap);

                /*前處理上傳平臺資料*/
                HttpContent content = new StringContent(soap, Encoding.UTF8, "application/soap+xml");
                string signStr = signBlock + soap;
                string signCode = Program.SHA256HexHashString(signStr);

                httpClient.DefaultRequestHeaders.Add("SignCode", signCode);
                
                HttpResponseMessage response = await httpClient.PostAsync(apiUrl, content);
                #region 處理呼叫完成 Web API 之後的回報結果
                if (response != null)
                {
                    if (response.IsSuccessStatusCode == true)
                    {
                        // 取得呼叫完成 API 後的回報內容
                        string responseBody = response.Content.ReadAsStringAsync().Result;
                        apiResponse apiresponse = Program.responseMsg(responseBody);

                        if (apiresponse.Code == "A04x000")
                        {
                            string sql = "update f_repair_mst set WriteDriveRecord = '" + apiresponse.Data + "' ,OPStatus=999 where repair_id= " + row["repair_id"].ToString();
                            MSSqlDB.ExecuteNonQuery(sql);
                            logger.Trace("Trace:" + sql);
                        }
                        else
                        {
                            string sql = "update f_repair_mst set WriteDriveRecord = '" + apiresponse.Code + ":" + apiresponse.Message + "' ,OPStatus=2 where repair_id= " + row["repair_id"].ToString();
                            MSSqlDB.ExecuteNonQuery(sql);
                            logger.Trace("Trace:" + sql);
                        }
                    }
                    else
                    {
                        logger.Trace("Error:" + response.StatusCode);
                    }
                }
                #endregion
            }
            catch (HttpRequestException e)
            {
                logger.Error("Message :{0} ", e.Message);
            }
        }
        static async Task DeleteMaintainRecord(DataRow row)
        {
            string apiUrl = Program.apiBaseUrl + "op=DeleteMaintainRecord";
            try
            {
                ServicePointManager.ServerCertificateValidationCallback = delegate { return true; };
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
                httpClient.DefaultRequestHeaders.Clear();
                httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", access_token);
                httpClient.DefaultRequestHeaders.ConnectionClose = true;
                string VD_NO = row["WriteDriveRecord"].ToString();//"VD020W-2022112800007";

                string MOD_USERNAME = MOD_USERNAME = row["update_user"].ToString();// row["MOD_USERNAME"].ToString();
                string MOD_DEPNAME = DEPNAME;// getParam("DEP_ORG", row["MOD_DEPNAME"].ToString());//查詢a_sysparam_data參數
                if (VD_NO == "" || VD_NO.IndexOf("刪除成功") > 0)//假如沒有單號，但OPStatus是-1，代表未曾上傳就被刪除，或已註記刪除成功，直接更新狀態為999
                {
                    string sql = "update f_repair_mst set OPStatus=999 where repair_id= " + row["repair_id"].ToString();
                    MSSqlDB.ExecuteNonQuery(sql);
                }
                else
                {
                    string soap = @"<soap:Envelope xmlns:soap=""http://www.w3.org/2003/05/soap-envelope"" xmlns:tem=""http://tempuri.org/""><soap:Header/><soap:Body><tem:DeleteMaintainRecord>" +
                    "<tem:VD_NO>" + VD_NO + "</tem:VD_NO><tem:MOD_USERNAME>" + MOD_USERNAME + "</tem:MOD_USERNAME><tem:MOD_DEPNAME>" + MOD_DEPNAME + "</tem:MOD_DEPNAME><tem:authKey>" + authKey + "</tem:authKey></tem:DeleteMaintainRecord></soap:Body></soap:Envelope>";
                    soap = soap.Replace(@"\", "");
                    logger.Trace("Trace:" + soap);

                    HttpContent content = new StringContent(soap, Encoding.UTF8, "application/soap+xml");
                    string signStr = signBlock + soap;
                    string signCode = Program.SHA256HexHashString(signStr);
                    httpClient.DefaultRequestHeaders.Add("SignCode", signCode);
                    #region 處理呼叫完成 Web API 之後的回報結果
                    using (HttpResponseMessage response = await httpClient.PostAsync(apiUrl, content))
                    {
                        if (response.IsSuccessStatusCode == true)
                        {
                            // 取得呼叫完成 API 後的回報內容
                            string responseBody = response.Content.ReadAsStringAsync().Result;
                            XmlDocument responsedoc = new XmlDocument();
                            responsedoc.LoadXml(responseBody);
                            apiResponse apiresponse = Program.responseMsg(responseBody);

                            if (apiresponse.Code == "A05x000")
                            {
                                string sql = "update f_repair_mst set WriteDriveRecord = '" + apiresponse.Message + "' ,OPStatus=999 where repair_id= " + row["repair_id"].ToString();
                                MSSqlDB.ExecuteNonQuery(sql);
                                logger.Trace("Trace:" + sql);
                               // Console.WriteLine("Trace: " + sql);
                            }
                            else
                            {
                                string sql = "update f_repair_mst set WriteDriveRecord = '" + apiresponse.Code + ":" + apiresponse.Message + "' ,OPStatus=2 where repair_id= " + row["repair_id"].ToString();
                                MSSqlDB.ExecuteNonQuery(sql);
                                logger.Trace("Trace:" + sql);
                               // Console.WriteLine("Trace: " + sql);
                            }
                        }
                        else
                        {
                            logger.Trace("Error:" + response.StatusCode);
                           // Console.WriteLine("Error: " + response.StatusCode);
                        }
                    }


                }

                #endregion
            }
            catch (HttpRequestException ex)
            {
                logger.Trace("Error:" + ex.Message);
            }
        }
        #endregion
        public static string getCause(string repair_id)
        {
            string response = "";
            try
            {
                StringBuilder sb = new StringBuilder();
                MSSqlDB.dtParameter.Clear();
                MSSqlDB.dtParameter.Add("repair_id", repair_id);
                string sql = "Select notify_item from f_repair_dtl where repair_id =@repair_id ";
                DataTable dt = MSSqlDB.GetDataTable(sql, "f_repair_dtl");
                foreach (DataRow row in dt.Rows)
                {
                    sb.Append(row["notify_item"].ToString().Replace("&", "＆") + ",");//&轉全形//Microsoft.VisualBasic.Strings.StrConv(sCAUSE, Microsoft.VisualBasic.VbStrConv.Wide, 0).ToLower().Trim(),//System.Web.HttpUtility.JavaScriptStringEncode(sCAUSE)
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
        public static string GetMaintainRecordJsRECDETAIL(string repair_id,string budget_area)
        {
            string response = "";
            try
            {
                MSSqlDB.dtParameter.Clear();
                MSSqlDB.dtParameter.Add("repair_id", repair_id);
                string sql = "SELECT  c.component_name as ITEM, str(round(c.budget" + budget_area + ",0)) as UPRICE ,c.UNIT ,str(round(c.count,0)) as QTY , str(round(c.budget" + budget_area + ",0) * round(c.count,0)) as AMT FROM dbo.f_repair_mst AS a " +
                    " INNER JOIN dbo.f_repair_dtl AS b ON a.repair_id = b.repair_id INNER JOIN dbo.e_component_mst AS c ON b.component_no = c.component_no " +
                    " WHERE a.repair_id =@repair_id ";
                DataTable dt = MSSqlDB.GetDataTable(sql, "f_repair_dtl");                
                response = JsonConvert.SerializeObject(dt, Newtonsoft.Json.Formatting.None);
                
            }
            catch (Exception ex)
            {
                logger.Trace("Error:" + ex.Message);
            }
            return response;
        }
    }

}
