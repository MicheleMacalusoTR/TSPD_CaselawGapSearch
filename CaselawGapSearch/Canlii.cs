using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Data;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using System.Collections;
using System.Xml;

namespace CaselawGapSearch
{
    public partial class Form1
    {
        private void CompareCanLiiFilesForNew()
        {
            if ((textBox1.Text.Trim() == String.Empty) & (textBox2.Text.Trim() == String.Empty))
            {
                MessageBox.Show("Choose files and rerun");
            }
            else if ((textBox1.Text.Trim() == String.Empty) & (textBox2.Text.Trim() != String.Empty))
            {

                this.UpdateNewFileToCanliiFileFormat();
                    
                this.LookupCasesAndWriteXml(textBox2.Text.Trim());
            }
            else
            {

                this.UpdateNewFileToCanliiFileFormat();

                this.CreateNewCasesOnlyFile();
            }
        }

        private void CreateNewCasesOnlyFile()
        {
            //## match cases and eliminate duplicates - new cases only
            String newfilestr = String.Empty;
            String previousfile = File.ReadAllText(textBox1.Text.Trim());
            String line;
            String jdate = String.Empty;

            //# loop through cases and compare old and new file
            System.IO.StreamReader newfile = new System.IO.StreamReader(textBox2.Text.Trim());
            while ((line = newfile.ReadLine()) != null)
            {
                String testline = line.Replace("-", String.Empty).Trim();
                int i = 0;
                bool result = int.TryParse(testline, out i);

                //# judgment date always first (and now a number for testing)
                if ((result == true)) { jdate = line.Trim(); }
                else if ((result == false) & (line.Trim() != String.Empty))
                {
                    //# compare with extraneous but delete from comparison
                    if (!(previousfile.Contains(line.Trim())))
                    {
                        String newline = Regex.Replace(line, @"\(CanLII\).*", "(CanLII)");
                        newfilestr = newfilestr + Environment.NewLine + jdate + Environment.NewLine + newline;
                    }
                }
            }

            //# write new cases only
            String outfilename = textBox2.Text.Trim() + "-NEWTEMP.txt";
            File.WriteAllText(outfilename, newfilestr);

            this.LookupCasesAndWriteXml(outfilename);
        }

        private DataSet SearchAlternateFields(String soc, String court, String judgmdate)
        {
            //# search by judgment date, soc and court [tough one because of soc variance]
            String[] socarr = this.GetSocArray(soc.Replace("'", "''"));
            DataSet ds = new DataSet();

            String connector = socarr[1].Trim();
            if (connector == "c.") { connector = "c"; }
            else if (connector == "v.") { connector = "v"; }

            String SqlStr = "SELECT * FROM CASES " +
                            "INNER JOIN CASE_CITATION ON CASES.CASE_NUMBER=CASE_CITATION.CASE_NUMBER " +
                            "INNER JOIN LOOKUP_COURT ON CASES.COURT_CODE=LOOKUP_COURT.COURT_CODE " +
                            "INNER JOIN LOOKUP_REFERENCE ON CASE_CITATION.REFERENCE_CODE=LOOKUP_REFERENCE.REFERENCE_CODE " +
                            "WHERE JUDGMENT_DATE = DATE '" + judgmdate +
                            "' AND COURT_NAME='" + court +
                            "' AND CLIC_PLAINTIFF='" + socarr[0].Trim() +
                            "' AND CONNECTOR_IND='" + connector +
                            "' AND CLIC_DEFENDANT='" + socarr[2].Trim() + "'";
            dataConReadOracle(SqlStr, "tbl", ds, ConnStr);

            return ds;
        }

        private String GetCourtNameFromReporter(String court, String rname)
        {
            //## get real court when Canlii is listed as court or add periods etc from canlii truncated court names

            if (court.ToUpper().Contains("CANLII")) { court = rname.Replace(" ", String.Empty); }
            else { court = court.Replace(" ", String.Empty); }

            //# add periods and spaces to court
            String newcourt = String.Empty;
            int i = 0;
            foreach (char c in court)
            {
                i++;
                newcourt = newcourt + c.ToString() + ".";
                if (i == 2) { newcourt = newcourt + " "; }
            }

            //# cleanup SCC etc. (not standard 4 letter court)
            if (newcourt.Trim() == "S.C. C.") { newcourt = "S.C.C."; }
            if (newcourt.Trim() == "C.S. C.") { newcourt = "C.S.C."; }
            if (newcourt.Trim() == "C.C. I.") { newcourt = "C.C.I."; }
            if (newcourt.Trim() == "N.L. P.C.") { newcourt = "N.L. Prov. Ct."; }

            if (newcourt.Trim() == "O.N. S.C.D.C.") { newcourt = "Ont. Div. Ct."; }    /// for Ont. Div. Court            
            if (newcourt.Trim() == "O.N. S.C.") { newcourt = "Ont. S.C.J."; }    /// for regular
            if (newcourt.Trim() == "O.N. S.C.S.M.") { newcourt = "Ont. S.C.J."; } // for Ont. Small Cl. Ct.

            return newcourt;
        }

        private String[] GetSocArray(String soc)
        {
            //# piece together the soc from the CCDB items

            String plaintiff = String.Empty;
            String connector = String.Empty;
            String defendant = String.Empty;

            //# Re + connectors
            if (soc.Contains("(Re)"))
            {
                plaintiff = soc.Replace(" (Re)", ", Re");
                defendant = "[NONE]";
            }
            else if (soc.Contains(" v. "))
            {
                connector = "v.";
            }
            else if (soc.Contains(" v "))
            {
                connector = "v";
            }
            else if (soc.Contains(" c. "))
            {
                connector = "c.";
            }
            else if (soc.Contains(" c "))
            {
                connector = "c";
            }

            //# plaintiff
            if (plaintiff == String.Empty)
            {
                plaintiff = Regex.Replace(soc, @"\s+" + connector + @"\s.*", String.Empty);
            }

            //# defendant
            if (defendant == "[NONE]")
            {
                defendant = String.Empty;
            }
            else
            {
                defendant = Regex.Replace(soc, @"^.*?\s+" + connector, String.Empty);

                //# eliminate non-soc in soc line after the defendant
                if (radioButton2.Checked == true)
                {
                    defendant = Regex.Replace(defendant, ", [1-2][0-9][0-9][0-9] .*", String.Empty);
                }
            }

            String[] socarr = { plaintiff.Trim(), connector.Trim(), defendant.Trim() };

            return socarr;
        }

        private String[] GetSearchTermsArray(String line)
        {
            //# cleanup strings
            String nline = line.Replace("  ", " ").Trim();
            String court = this.GetCourtFromLine(nline);
            nline = line.Replace(court, String.Empty).Trim();
            String[] parts = nline.Replace(",", " ").Replace("  ", " ").Split(' ');

            //# add to array
            String year = parts[parts.Length - 3].Trim();
            String rname = parts[parts.Length - 2].Trim();
            String page = parts[parts.Length - 1].Trim();

            //# judges create multiple rows so exclude
            String SqlStr = "SELECT * FROM CASES " +
                            "INNER JOIN CASE_CITATION ON CASES.CASE_NUMBER=CASE_CITATION.CASE_NUMBER " +
                            "INNER JOIN LOOKUP_COURT ON CASES.COURT_CODE=LOOKUP_COURT.COURT_CODE " +
                            "INNER JOIN LOOKUP_REFERENCE ON CASE_CITATION.REFERENCE_CODE=LOOKUP_REFERENCE.REFERENCE_CODE " +
                            "WHERE CITATION_YEAR='" + year +
                            "' AND REFERENCE_NAME='" + rname +
                            "' AND PAGE_NUMBER='" + page + "'";

            //# cite array
            String cite = String.Empty;
            cite = year + " " + rname + " " + page;

            //# court array
            court = court.Replace("(", String.Empty).Replace(")", String.Empty);
            court = this.GetCourtNameFromReporter(court, rname);

            //# soc array
            String soc = Regex.Replace(nline, @", " + cite + ".*", String.Empty);
            soc = soc.Replace("\"", "&quot;");

            //# array itself
            String[] sarr = { SqlStr, cite.Trim(), soc.Trim(), court.Trim() };

            return sarr;
        }

        private String GetCourtFromLine(String line)
        {
            String court = String.Empty;
            MatchCollection matches = Regex.Matches(line, @"\(.*?\)", RegexOptions.RightToLeft);
            if (matches.Count == 0)
            {
                MessageBox.Show(line + Environment.NewLine + "has no court");
            }
            else
            {
                foreach (Match match in matches)
                {
                    court = match.ToString().Trim();
                    break;
                }
            }

            //## corrections made after this.

            return court;
        }

        private String GetCCDBNUMs(DataSet ds)
        {
            //##  if neutral cite match multiples likely means error in one of the cites in the CCDB
            //##  soc + year + court search may have multiples

            //# get array of unique items
            ArrayList ccdbnumsArr = new ArrayList();
            foreach (DataRow row in ds.Tables[0].Rows)
            {
                String rccdbnum = row["CASE_NUMBER"].ToString().Trim();

                if (!(ccdbnumsArr.Contains(rccdbnum)))
                {
                    ccdbnumsArr.Add(rccdbnum);
                }
            }

            //# now add these to string
            String ccdbnums = String.Empty;
            int i = 0;
            foreach (String ccdbnum in ccdbnumsArr)
            {
                i++;
                if (i != ccdbnumsArr.Count)
                {
                    ccdbnums = ccdbnums + ccdbnum + ";";
                }
                else
                {
                    ccdbnums = ccdbnums + ccdbnum;
                }
            }

            return ccdbnums;
        }

        private String CleanupCCDBNUMs(String ccdbnums)
        {
            //# cleanup ccdbnums
            ccdbnums = ccdbnums.Trim();
            if (ccdbnums.StartsWith(";")) { ccdbnums = ccdbnums.TrimStart(';'); }
            else if (ccdbnums.EndsWith(";")) { ccdbnums = ccdbnums.TrimEnd(';'); }
            return ccdbnums;
        }

        private String GetCarswellCite(String ccdbnums)
        {
            String[] ccdbnumsarr = ccdbnums.Split(';');
            String carswellcite = String.Empty;
            foreach (String ccdbnum in ccdbnumsarr)
            {
                //# judges create multiple rows so exclude
                String SqlStr = "SELECT * FROM CASES " +
                "INNER JOIN CASE_CITATION ON CASES.CASE_NUMBER=CASE_CITATION.CASE_NUMBER " +
                "INNER JOIN LOOKUP_COURT ON CASES.COURT_CODE=LOOKUP_COURT.COURT_CODE " +
                "INNER JOIN LOOKUP_REFERENCE ON CASE_CITATION.REFERENCE_CODE=LOOKUP_REFERENCE.REFERENCE_CODE " +
                "WHERE CASES.CASE_NUMBER='" + ccdbnum.Trim() + "'";

                //# get ccdbnums and loop through looking for Carswell cites - can be multiples
                DataSet dsc = new DataSet();
                dataConReadOracle(SqlStr, "tbl", dsc, ConnStr);

                foreach (DataRow row in dsc.Tables[0].Rows)
                {
                    if (row["REFERENCE_NAME"].ToString().Contains("Carswell"))
                    {
                        carswellcite = carswellcite +
                                "; " + row["CITATION_YEAR"].ToString() +
                                " " + row["REFERENCE_NAME"].ToString() +
                                " " + row["PAGE_NUMBER"].ToString();
                        carswellcite = carswellcite.Trim();
                    }
                }
            }

            if (carswellcite.StartsWith(";")) { carswellcite = carswellcite.Substring(1).Trim(); }

            return carswellcite;
        }

        private String GetCode(String ccdbnums, String carswellcite, String matchstr)
        {
            //# this is arbitrary but useful

            // A0 - no case
            // A1 – case in ccdb but no Carswell cite (stub)
            // A2 - multiple matches (send to Altaf - may be error)
            // A3 - both (SOC, JudgDate, Court)
            // A4 - both (modified SOC, JudgDate, Court)
            // A5 - both (Neutral cite)
            // A6 - no case (duplicate)


            //# an empty string counted as 1 in an array so avoid that
            int c = 0;
            if (ccdbnums.Trim() != String.Empty)
            {
                String[] ccdbnumsarr = ccdbnums.Split(';');
                c = ccdbnumsarr.Count();
            }

            String code = String.Empty;
            if (c == 0)
            {
                code = "A0";
            }
            else if (c >= 2)
            {
                code = "A2";
            }
            if (c == 1)
            {
                if (carswellcite == String.Empty)
                {
                    code = "A1";
                }
                else
                {
                    if (matchstr.Contains(" + "))
                    {
                        if (matchstr.Contains("CONNECTOR SWITCHED"))
                        {
                            code = "A4";
                        }
                        else
                        {
                            code = "A3";
                        }
                    }
                    else
                    {
                        code = "A5";
                    }
                }
            }

            return code;
        }

        private String GetDecinum(DataSet ds)
        {
            String decinum = String.Empty;
            foreach (DataRow row in ds.Tables[0].Rows)
            {
                if (decinum == String.Empty)
                {
                    decinum = row["TRACKING_FILE_NUMBER"].ToString().Trim();
                }
                else
                {
                    if (!(decinum.Contains(row["TRACKING_FILE_NUMBER"].ToString().Trim())))
                    {
                        decinum = decinum + ";" + row["TRACKING_FILE_NUMBER"].ToString().Trim();
                    }
                }
            }

            return decinum;
        }

        private void InitiateProgressBar(int max)
        {
            progressBar1.Minimum = 0;
            progressBar1.Maximum = max;
            progressBar1.Value = 0;
        }

        private void UpdateProgressBar(int p, int m)
        {
            progressBar1.Value = p;
            label2.Text = "Cases processed: " + (p / 2).ToString() + "/" + (m / 2).ToString();
            label2.Left = (this.ClientSize.Width - label2.Size.Width) / 2;

            System.Windows.Forms.Application.DoEvents();
        }


        private void UpdateNewFileToCanliiFileFormat()
        {
            //## New canlii format wraps line and uses a tab - need to split lines

            //# loop through lines and split
            System.IO.StreamReader newfile = new System.IO.StreamReader(textBox2.Text.Trim());
            String line;
            String splitfilestr = String.Empty;
            while ((line = newfile.ReadLine()) != null)
            {
                line = line.Replace("\t", Environment.NewLine);
                splitfilestr = splitfilestr + line + Environment.NewLine;
            }

            //# add eof line
            splitfilestr = splitfilestr + Environment.NewLine;
 
            //# now backup file
            String sourceFilePath = textBox2.Text.Trim();
            String destinationFilePath = textBox2.Text.Trim() + ".bak";
            File.Copy(sourceFilePath, destinationFilePath);

            // # close streamreader
            newfile.Close();

            // # overwrite file
            File.WriteAllText(sourceFilePath, splitfilestr);
        }


    }
}
