using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.IO;
using System.Text.RegularExpressions;
using System.Data;

namespace CaselawGapSearch
{
    public partial class Form1
    {

        //## assume one file (no comparison for LexisNexis)

        //## A - matched on Court, Judgment Date and docket
        //## B - matched on Court, Judgment Date and %docket%
        //## C - matched on Court, Judgment Date and Style of Cause
        //## D - matched on Court, Judgment Date and modified Style of Cause (Ltd. to Limited, etc.)
        //## E - no matches

        private void CompareOMBFilesForNew()
        {

            if ((textBox1.Text.Trim() == String.Empty) & (textBox2.Text.Trim() == String.Empty))
            {
                MessageBox.Show("Choose files and run");
            }
            else if ((textBox1.Text.Trim() == String.Empty) & (textBox2.Text.Trim() != String.Empty))
            {
                String caselines = this.ProcessRawOMBtextFile();
                this.LookupOMBcases(caselines);
            }
            else
            {
                MessageBox.Show("No Comparison function enabled for LexisNexis courts");
            }
        }

        private String ProcessRawOMBtextFile()
        {
            String pfilename = textBox2.Text.Trim();
            String caseline = String.Empty;
            var lines = File.ReadLines(pfilename);

            foreach (var line in lines)
            {

                String newline = line;
                if (line.Trim().Contains("Results list for:citation"))
                {
                    //# line starts "1." which confuses real case "1." below
                    newline = String.Empty;
                }

                //# get soc, docket and judgment date
                if (newline.Trim().StartsWith("... "))
                {
                    String odocket = this.GetOMBdocket(newline);
                    caseline = caseline + odocket;
                }
                else if (newline.Trim().StartsWith("Date:"))
                {
                    String odate = newline.Replace("Date:", String.Empty).Trim();
                    caseline = caseline + ";" + odate + Environment.NewLine;
                }
                else if (newline.Trim().StartsWith("Results for:"))
                {
                    if (newline.Contains("O.M.B.D."))
                    {
                        court = "O.M.B.";
                    }
                    else if (newline.Contains("LNONLPAT"))
                    {
                        court = "Ont. L.P.A.T.";
                    }
                }
                else
                {
                    //# check if line starts with a number
                    String num = this.NumberStartLine(newline);
                    if (num != String.Empty)
                    {
                        String osoc = newline.Replace(num + ".", String.Empty);
                        osoc = Regex.Replace(osoc, @", \[\d+\].*", String.Empty).Trim();
                        caseline = caseline + osoc + ";";
                    }
                }

                caseline = caseline.Replace(",,", ",");
            }

            return caseline;
        }

        private void LookupOMBcases(String caselines)
        {
            //# initiate progressbar
            int p = 0;

            //# get and preserve judgment date for next line
            String judgmdate = String.Empty;
            int max = caselines.Split('\n').Length;

            //# Loop through all lines and extract the ones with soc, judgment date and docket
            String output = String.Empty;
            using (StringReader reader = new StringReader(caselines))
            {
                //# loop through lines in file
                String line;
                while ((line = reader.ReadLine()) != null)
                {
                    //# count lines and start progressbar/update progressbar
                    if (p == 0) { this.InitiateProgressBar(max); }
                    p++;
                    this.UpdateProgressBar(p, max);

                    //# get data                     
                    String[] words = line.Split(';');
                    String soc = @"""" + words[0] + @""""; // for csv files

                    String docket = words[1];
                    String jdate = words[2];
                    jdate = this.FixJudgmentDateForOracle(jdate);

                    //# query Oracle
                    DataSet ds = new DataSet();

                    String SqlStr = "SELECT * FROM CASES " +
                            "INNER JOIN LOOKUP_COURT ON CASES.COURT_CODE=LOOKUP_COURT.COURT_CODE " +
                            "WHERE JUDGMENT_DATE = DATE'" + jdate +
                            "' AND COURT_NAME='" + court +
                            "' AND DOCKET ='" + docket + "'";

                    //# read the CCDB
                    dataConReadOracle(SqlStr, "tbl", ds, ConnStr);

                    //# searches
                    if (ds.Tables[0].Rows.Count != 0)
                    {
                        output = this.SearchOMDfields(soc, docket, jdate, output, ds);
                    }
                    else
                    {
                        //# 0 matches so search using LIKE then SOC
                        output = this.SearchAlternateOMDfields1(soc, docket, jdate, output);
                    }
                }
            }

            //# output file
            String datetimestr = DateTime.Now.ToString("yyyyMMddHHmm");
            String filename = textBox2.Text.Replace(".txt", String.Empty) + "-" + datetimestr + ".csv";
            File.WriteAllText(filename, output);
        }

        private String SearchOMDfields(String soc, String docket, String jdate, String output, DataSet ds)
        {
            //# get ccdbnums
            String ccdbnums = this.GetCCDBNUMs(ds);

            //# get Carswell cite
            String carswellcite = String.Empty;

            //# get carswell cites
            //# already not equals zero
            carswellcite = this.GetCarswellCite(ccdbnums);
            String decinum = this.GetDecinum(ds);

            //# write it to a string
            output = output + "A," + soc + "," + docket + "," + jdate + "," + ds.Tables[0].Rows.Count.ToString() + "," +
                     ccdbnums + "," + decinum + "," + carswellcite + Environment.NewLine;
            output = output.Replace(",,", ",");

            return output;
        }

        private String SearchAlternateOMDfields1(String soc, String docket, String jdate, String output)
        {
            //# clean up docket
            if (docket.Trim() == String.Empty)
            {
                docket = "[None]";
            }

            //# query Oracle
            DataSet ds = new DataSet();

            String SqlStr = "SELECT * FROM CASES " +
                    "INNER JOIN LOOKUP_COURT ON CASES.COURT_CODE=LOOKUP_COURT.COURT_CODE " +
                    "WHERE JUDGMENT_DATE = DATE'" + jdate +
                    "' AND COURT_NAME='" + court +
                    "' AND DOCKET LIKE '%" + docket + "%'";

            //# read the CCDB
            dataConReadOracle(SqlStr, "tbl", ds, ConnStr);

            //# get ccdbnums
            String ccdbnums = this.GetCCDBNUMs(ds);

            //# get Carswell cite
            String carswellcite = String.Empty;

            //# get carswell cites
            if (ds.Tables[0].Rows.Count != 0)
            {
                carswellcite = this.GetCarswellCite(ccdbnums);
            }

            //# write it to a string

            //# if ds = 0 then use C
            if (ds.Tables[0].Rows.Count != 0)
            {
                String decinum = this.GetDecinum(ds);
                output = output + "B," + soc + "," + docket + "," + jdate + "," + ds.Tables[0].Rows.Count.ToString() + "," +
                     ccdbnums + "," + decinum + "," + carswellcite + Environment.NewLine;
            }
            else
            {
                //# try the SOC
                output = this.SearchAlternateOMDfields2(soc, docket, jdate, output);
            }

            output = output.Replace(",,", ",");

            return output;
        }

        private String SearchAlternateOMDfields2(String soc, String docket, String jdate, String output)
        {
            String soc1 = soc.Replace("'", "''").Replace(@"""", String.Empty);
            String[] socarr = this.GetSocArray(soc1);

            DataSet ds = new DataSet();
            String connector = socarr[1].Trim();
            if (connector == "c.") { connector = "c"; }
            else if (connector == "v.") { connector = "v"; }

            String SqlStr = "SELECT * FROM CASES " +
                  "INNER JOIN LOOKUP_COURT ON CASES.COURT_CODE=LOOKUP_COURT.COURT_CODE " +
                  "WHERE JUDGMENT_DATE = DATE'" + jdate +
                  "' AND CLIC_PLAINTIFF='" + socarr[0].Trim() +
                  "' AND CONNECTOR_IND='" + connector +
                  "' AND CLIC_DEFENDANT='" + socarr[2].Trim() +
                  "' AND COURT_NAME='" + court + "'";

            //MessageBox.Show(SqlStr);


            //# read the CCDB
            dataConReadOracle(SqlStr, "tbl", ds, ConnStr);

            //# get ccdbnums
            String ccdbnums = this.GetCCDBNUMs(ds);

            //# get Carswell cite
            String carswellcite = String.Empty;

            //# get carswell cites
            if (ds.Tables[0].Rows.Count != 0)
            {
                carswellcite = this.GetCarswellCite(ccdbnums);
            }

            //# write it to a string
            if (ds.Tables[0].Rows.Count != 0)
            {
                String decinum = this.GetDecinum(ds);
                output = output + "C," + soc + "," + docket + "," + jdate + "," + ds.Tables[0].Rows.Count.ToString() + "," +
                         ccdbnums + "," + decinum + "," + carswellcite + Environment.NewLine;
            }
            else
            {
                //# one more time using %docket
                output = this.SearchAlternateOMDfields3(soc, docket, jdate, output, connector, socarr[0].Trim(), socarr[2].Trim());
            }

            output = output.Replace(",,", ",");

            return output;
        }

        private String SearchAlternateOMDfields3(String soc, String docket, String jdate, String output, 
                                                 String connector, String plaintiff, String defendant)
        {

            //## this one not doing anythinng = delete or different search


            //# get data
            DataSet ds = new DataSet();

            //# CCDB now allows "Limited" etc. 
            plaintiff = plaintiff.Replace("Ltd.", "Limited").Replace("Corp.", "Corporation").Replace("Inc.", "Incorporated");
            defendant = defendant.Replace("Ltd.", "Limited").Replace("Corp.", "Corporation").Replace("Inc.", "Incorporated");
            
            String SqlStr = "SELECT * FROM CASES " +
                   "INNER JOIN LOOKUP_COURT ON CASES.COURT_CODE=LOOKUP_COURT.COURT_CODE " +
                   "WHERE JUDGMENT_DATE = DATE'" + jdate +
                   "' AND CLIC_PLAINTIFF='" + plaintiff +
                   "' AND CONNECTOR_IND='" + connector +
                   "' AND CLIC_DEFENDANT='" + defendant +
                   "' AND COURT_NAME='" + court + "'";
            
            //# read the CCDB
            dataConReadOracle(SqlStr, "tbl", ds, ConnStr);

            //# get ccdbnums
            String ccdbnums = this.GetCCDBNUMs(ds);

            //# get Carswell cite
            String carswellcite = String.Empty;

            //# get carswell cites
            if (ds.Tables[0].Rows.Count != 0)
            {
                carswellcite = this.GetCarswellCite(ccdbnums);
            }

            //# write it to a string
            if (ds.Tables[0].Rows.Count != 0)
            {
                String decinum = this.GetDecinum(ds);
                output = output + "D," + soc + "," + docket + "," + jdate + "," + ds.Tables[0].Rows.Count.ToString() + "," +
                         ccdbnums + "," + decinum + "," + carswellcite + Environment.NewLine;
            }
            else
            {
                String decinum = this.GetDecinum(ds);
                output = output + "E," + soc + "," + docket + "," + jdate + "," + ds.Tables[0].Rows.Count.ToString() + "," +
                  ccdbnums + "," + decinum + "," + carswellcite + Environment.NewLine;
            }

            output = output.Replace(",,", ",");

            return output;
        }

        private String GetOMBdocket(String line)
        {
            String docket = String.Empty;

            String[] words = line.Split(' ');
            foreach (String word in words)
            {

                if ((court == "O.M.B.") | (court == "Ont. L.P.A.T."))
                {
                    if ((word.Trim().StartsWith("PL")) | (word.Trim().StartsWith("LC")) | (word.Trim().StartsWith("MM")) |
                        (word.Trim().StartsWith("DC")) | (word.Trim().StartsWith("FI")))
                    {
                        docket = word.Trim();
                        break;
                    }
                }
                else if (court == "Ont. L.A.T.")
                {
                    Match m = Regex.Match(word, "/[A-Z]");
                    if (m.Success)
                    {
                        docket = word.Trim();
                        break;
                    }
                }
            }

            //# cleanup
            if (docket.Contains("-"))
            {
                docket = Regex.Replace(docket, "-.*", String.Empty);
            }

            //# empty docket
            if (docket.Trim() == String.Empty)
            {
                docket = "[None]";
            }

            //# some problem dockets
            docket = docket.Replace(",", String.Empty).Trim();

            return docket;
        }

        private String FixJudgmentDateForOracle(String jdate)
        {
            jdate = jdate.Replace(",", String.Empty);
            String[] dwords = jdate.Split(' ');
            String newjdate = dwords[2] + "-" + dwords[0] + "-" + dwords[1];

            newjdate = newjdate.Replace("Jan", "01").Replace("Feb", "02").Replace("Mar", "03").Replace("Apr", "04")
                                    .Replace("May", "05").Replace("Jun", "06").Replace("Jul", "07")
                                    .Replace("Aug", "08").Replace("Sep", "09").Replace("Oct", "10")
                                    .Replace("Nov", "11").Replace("Dec", "12").Trim();

            return newjdate;
        }

        private String NumberStartLine(String newline)
        {
            String[] words = newline.Trim().Split(' ');
            Boolean isnum = false;
            String num = words[0].Trim();
            if (num.EndsWith("."))
            {
                num = num.Remove(num.Length - 1);

                int n;
                isnum = int.TryParse(num, out n);
            }

            if (isnum == false)
            {
                num = String.Empty;
            }

            return num;
        }

    }
}
