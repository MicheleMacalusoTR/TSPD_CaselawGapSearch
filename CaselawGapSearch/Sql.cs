using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Data;
using System.Windows.Forms;

//using Oracle.DataAccess.Client;
//using Oracle.DataAccess.Types;

using Oracle.ManagedDataAccess.Client;
//using Oracle.ManagedDataAccess.EntityFramework;


namespace CaselawGapSearch
{
    public partial class Form1
    {
        public static void dataConReadOracle(string sqlStr, string dsTblNameOrNullForCmd, DataSet ds, string connStr)
        {
            //try
            //{
            //    OracleConnection conn = new OracleConnection(connStr);
            //    conn.Open();
            //    ds.Clear();
            //    OracleCommand selectCmd = conn.CreateCommand();
            //    selectCmd.CommandText = sqlStr;
            //    OracleDataAdapter adp = new OracleDataAdapter(selectCmd);

            //    adp.Fill(ds, dsTblNameOrNullForCmd);
            //    conn.Close();
            //}
            //catch (ArgumentNullException ex)
            //{
            //    MessageBox.Show("exception: " + Environment.NewLine + ex.ToString());
            //}

                OracleConnection conn = new OracleConnection(connStr);

                try
                {
                    conn.Open();
            }
            catch (ArgumentNullException ex)
            {
                MessageBox.Show("exception: " + Environment.NewLine + ex.ToString());
            }


                ds.Clear();
                OracleCommand selectCmd = conn.CreateCommand();
                selectCmd.CommandText = sqlStr;
                OracleDataAdapter adp = new OracleDataAdapter(selectCmd);

                adp.Fill(ds, dsTblNameOrNullForCmd);
                conn.Close();




        }















    }
}
