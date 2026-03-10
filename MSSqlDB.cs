using NLog;
using System;
using System.Collections;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;


namespace MyAPI
{
    public class MSSqlDB
    {
        public Logger logger
        {
            get
            {
                return LogManager.GetCurrentClassLogger();
            }
        }

        public static SqlConnection conn;
        public static string ConnStr = ConfigurationManager.ConnectionStrings["TDOS"].ToString();
        public static Hashtable dtParameter = new Hashtable();

        public static DataTable GetDataTable(string SQL, string dtName)
        {
            try
            {
                DataTable dt = new DataTable(dtName);
                SqlCommand cmd;
                using (SqlConnection conn = new SqlConnection(ConnStr))
                {
                    conn.Open();
                    cmd = new SqlCommand(SQL, conn);
                    cmd.CommandTimeout = 80000;

                    foreach (string key in dtParameter.Keys)
                    {
                        cmd.Parameters.AddWithValue("@" + key, dtParameter[key].ToString());
                    }

                    SqlDataAdapter da = new SqlDataAdapter(cmd);
                    da.Fill(dt);

                    return dt;
                }
            }
            catch (Exception ex)
            {

                LogManager.GetCurrentClassLogger().Fatal(ex);
            }

            return null;
        }

        public static int ExecuteNonQuery(string SQL)
        {
            int ReturnValue = -1;

            using (conn = new SqlConnection(ConnStr))
            {
                using (SqlCommand cmd = new SqlCommand(SQL, conn))
                {
                    try
                    {
                        if (conn.State != ConnectionState.Open)
                        {
                            conn.Open();
                        }

                        foreach (string key in dtParameter.Keys)
                        {
                            if (dtParameter[key] != null)
                            {
                                cmd.Parameters.AddWithValue("@" + key, dtParameter[key].ToString());
                            }
                            else
                            {
                                cmd.Parameters.AddWithValue("@" + key, DBNull.Value);
                            }
                        }
         
                        // Execute INSERT statement
                        object id = cmd.ExecuteScalar();
                        if (id != null)
                        {
                            ReturnValue = Convert.ToInt32(id);
                        }
                    }
                    catch (Exception ex)
                    {
                        LogManager.GetCurrentClassLogger().Fatal(ex);
                        ReturnValue = -1;
                    }
                    finally
                    {
                        if (conn.State != ConnectionState.Closed)
                        {
                            conn.Close();
                        }
                    }
                }

            }

            return ReturnValue;
        }
    }
}
