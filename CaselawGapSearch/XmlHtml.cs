using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Data;
using System.Xml;
using System.Xml.XPath;
using System.Xml.Linq;
using System.IO;
using System.Text.RegularExpressions;
using System.Collections;
using System.Windows.Forms;


namespace CaselawGapSearch
{
    public partial class Form1
    {

        //## create html output for easy exploring for eg. NB with no neutral cite
        
        //# global variables
        String htmlstr = String.Empty;
        String ccdburl = "http://gwprd.int.carswell.com/ccdb/cgi-bin/ccdbnum.pl/";
        
        private void LookupCasesAndWriteXml(String wfilename)
        {
                //# progress bar
                this.ProgressLabel(label1, "Processing " + wfilename.Replace(wfolder, String.Empty) + "... please wait ...");

                //# get output filenames
                Encoding utf8 = Encoding.UTF8;
                String outfilename = wfilename.Replace(".txt", "-ccdb_match.xml").Replace("-NEWTEMP.txt", String.Empty);

                //# Build xml
                XmlDocument xdoc = new XmlDocument();
                xdoc = this.LookupCanliiCasesXml(wfilename);

                //# Build and Write Html
                this.BuildHtmlNodeFromXml(xdoc);
                File.WriteAllText(outfilename.Replace(".xml", ".html"), htmlstr, utf8);

                //# delete unecessary nodes so they don't appear in xslx
                xdoc = this.RemoveNode(xdoc, "//Search_Term");
                xdoc = this.RemoveNode(xdoc, "//Court");

                //# Output xml
                String xdocouterxml = xdoc.OuterXml.Replace(Environment.NewLine + Environment.NewLine + Environment.NewLine,
                                                            Environment.NewLine);
                File.WriteAllText(outfilename, xdocouterxml, utf8);
           
            //# write a copy of the file to merge (see Merged.cs)
            String mergeoutfilename = outfilename.Replace(@"\CanLii Compare", @"\CanLii Compare\CasegapMerge");
            File.WriteAllText(mergeoutfilename, xdocouterxml, utf8);
        }

        private XmlDocument RemoveNode(XmlDocument xdoc, String searchterm)
        {
            XmlNodeList xn = xdoc.SelectNodes(searchterm);
            foreach (XmlNode xe in xn)
            {
                xe.ParentNode.RemoveChild(xe);
            }

            return xdoc;
        }

        private XmlDocument LookupCanliiCasesXml(String wfilename)
        {
            //# create 
            String xmlstr = String.Empty;

            //# initiate progressbar
            int p = 0;

            //# get and preserve judgment date for next line
            String judgmdate = String.Empty;

            int max = File.ReadLines(wfilename).Count(); // odd to redo but apparently the fastest way
            
            //# read canlii file line by line and for case lines
            foreach (string line in File.ReadLines(wfilename))
            {
                //# count lines and start progressbar/update progressbar
                if (p == 0) { this.InitiateProgressBar(max); }
                p++;
                this.UpdateProgressBar(p, max);

                String testline = line.Replace("-", String.Empty).Trim();
                int i = 0;
                bool result = int.TryParse(testline, out i); //i now = 108  

                //# judgment date always first
                if ((result == true)) { judgmdate = line.Trim(); }
                else if ((result == false) & (line.Trim() != String.Empty))
                {
                    String newline = Regex.Replace(testline, @"\(CanLII\).*", "(CanLII)");  // sometimes canlii slips in other cites like SCR
                    xmlstr = this.CreateXmlFromCCDBLookup(xmlstr, newline, judgmdate);
                }
            }

            //# see if A0's are duplicates
            XmlDocument xdoc = this.CheckNonMatchesXmlForDuplicates(xmlstr);

            return xdoc;
        }

        private String CreateXmlFromCCDBLookup(String xmlstr, String line, String judgmdate)
        {
            //# get data
            String[] sarr = this.GetSearchTermsArray(line);
            String SqlStr = sarr[0];
            String cite = sarr[1];
            String soc = sarr[2];
            String court = sarr[3];

            DataSet ds = new DataSet();
            String matchstr = String.Empty;



            //==============================================================================


            ////# different search terms depending on 
            //if (!(cite.ToUpper().Contains(" CANLII ")))
            //{
            //    dataConReadOracle(SqlStr, "tbl", ds, ConnStr);
            //    matchstr = cite;
            //}
            //else
            //{
            //    ds = this.SearchAlternateFields(soc, court, judgmdate);
            //    matchstr = soc + " + " + court + " + " + judgmdate;
            //    if (ds.Tables[0].Rows.Count == 0)
            //    {
            //        //# switching connectors will sometimes do it since CCDB uses one record per case (with both languages)
            //        String altsoc = String.Empty;
            //        if (soc.Contains(" v ")) { altsoc = soc.Replace(" v ", " c "); }
            //        else if (soc.Contains(" c ")) { altsoc = soc.Replace(" c ", " v "); }

            //        if (altsoc != soc)
            //        {
            //            ds = this.SearchAlternateFields(altsoc, court, judgmdate);

            //            if (ds.Tables[0].Rows.Count != 0)
            //            {
            //                matchstr = altsoc + " [CONNECTOR SWITCHED, was: " + soc + "] + " + court + " + " + judgmdate;
            //            }
            //        }
            //    }
            //}



            //# different search terms depending on 
            //# (1) direct match including CanLII cites (previously not in CCDB)
            dataConReadOracle(SqlStr, "tbl", ds, ConnStr);
            matchstr = cite;

            //# (2) Alternative search 
            if (ds.Tables[0].Rows.Count == 0)
            {
                ds = this.SearchAlternateFields(soc, court, judgmdate);
                matchstr = soc + " + " + court + " + " + judgmdate;
                if (ds.Tables[0].Rows.Count == 0)
                {
                    //# switching connectors will sometimes do it since CCDB uses one record per case (with both languages)
                    String altsoc = String.Empty;
                    if (soc.Contains(" v ")) { altsoc = soc.Replace(" v ", " c "); }
                    else if (soc.Contains(" c ")) { altsoc = soc.Replace(" c ", " v "); }

                    if (altsoc != soc)
                    {
                        ds = this.SearchAlternateFields(altsoc, court, judgmdate);

                        if (ds.Tables[0].Rows.Count != 0)
                        {
                            matchstr = altsoc + " [CONNECTOR SWITCHED, was: " + soc + "] + " + court + " + " + judgmdate;
                        }
                    }
                }
            }

                                          
            //==============================================================================


            //# get Carswell cite
            String carswellcite = String.Empty;

            //# get ccdbnums
            String ccdbnums = this.GetCCDBNUMs(ds);

            //# get carswell cites
            if (ds.Tables[0].Rows.Count != 0)
            {
                carswellcite = this.GetCarswellCite(ccdbnums);
            }

            //# get code
            String code = this.GetCode(ccdbnums, carswellcite, matchstr);

            //# get ccdbnums
            ccdbnums = this.CleanupCCDBNUMs(ccdbnums);

            //# get the decinum
            String decinum = this.GetDecinum(ds);

            //# write matches string
            xmlstr = this.CreateXmlNode(ds, line, xmlstr, code, matchstr, carswellcite, ccdbnums, judgmdate, court, decinum);
            
            return xmlstr;
        }

        private String CreateXmlNode(DataSet ds, String line, String xmlstr, String code, String matchstr,
                             String carswellcite, String ccdbnums, String judgmdate, String court, String decinum)
        {
            //# get sort attribute
            String sortatt = code + ": " + line.ToLower().Replace("\"", String.Empty);

            if (ds.Tables[0].Rows.Count == 1)
            {
                xmlstr = xmlstr +
                        "<LINE sort=\"" + sortatt + "\">" + Environment.NewLine +
                         "  <Code>" + code.Trim() + "</Code>" + Environment.NewLine +
                         "  <Match_Count>" + ds.Tables[0].Rows.Count.ToString() + "</Match_Count>" + Environment.NewLine +
                         "  <Judgment_Date>" + judgmdate + "</Judgment_Date>" +
                         "  <CanLII_Case>" + line + "</CanLII_Case>" + Environment.NewLine +
                         "  <Ccdbnum>" + ds.Tables[0].Rows[0]["CASE_NUMBER"].ToString() + "</Ccdbnum>" + Environment.NewLine +
                         "  <Decinum>" + decinum + "</Decinum>" + Environment.NewLine +
                         "  <Carswell_Cites>" + carswellcite + "</Carswell_Cites>" + Environment.NewLine +
                         "  <Note>" + String.Empty + "</Note>" + Environment.NewLine +
                         "  <Search_Term>" + matchstr + "</Search_Term>" + Environment.NewLine +
                         "  <Court>" + court + "</Court>" + Environment.NewLine +
                         "</LINE>" + Environment.NewLine;
            }
            else if (ds.Tables[0].Rows.Count > 1)
            {

                xmlstr = xmlstr +
                        "<LINE sort=\"" + sortatt + "\">" + Environment.NewLine +
                        "  <Code>" + code.Trim() + "</Code>" + Environment.NewLine +
                        "  <Match_Count>" + ds.Tables[0].Rows.Count.ToString() + "</Match_Count>" + Environment.NewLine +
                        "  <Judgment_Date>" + judgmdate + "</Judgment_Date>" +
                        "  <CanLII_Case>" + line + "</CanLII_Case>" + Environment.NewLine +
                        "  <Ccdbnum>" + ccdbnums + "</Ccdbnum>" + Environment.NewLine +
                        "  <Decinum>" + decinum + "</Decinum>" + Environment.NewLine +
                        "  <Carswell_Cites>" + carswellcite + "</Carswell_Cites>" + Environment.NewLine +
                        "  <Note>" + String.Empty + "</Note>" + Environment.NewLine +
                        "  <Search_Term>" + matchstr + "</Search_Term>" + Environment.NewLine +
                        "  <Court>" + court + "</Court>" + Environment.NewLine +
                        "</LINE>" + Environment.NewLine;
            }
            else // 0
            {
                xmlstr = xmlstr +
                        "<LINE sort=\"" + sortatt + "\">" + Environment.NewLine +
                         "  <Code>" + code.Trim() + "</Code>" + Environment.NewLine +
                         "  <Match_Count>" + ds.Tables[0].Rows.Count.ToString() + "</Match_Count>" + Environment.NewLine +
                         "  <Judgment_Date>" + judgmdate + "</Judgment_Date>" +
                         "  <CanLII_Case>" + line + "</CanLII_Case>" + Environment.NewLine +
                         "  <Ccdbnum>" + String.Empty + "</Ccdbnum>" + Environment.NewLine +
                         "  <Decinum>" + decinum + "</Decinum>" + Environment.NewLine +
                         "  <Carswell_Cites>" + String.Empty + "</Carswell_Cites>" + Environment.NewLine +
                         "  <Note>" + String.Empty + "</Note>" + Environment.NewLine +
                         "  <Search_Term>" + matchstr + "</Search_Term>" + Environment.NewLine +
                         "  <Court>" + court + "</Court>" + Environment.NewLine +
                         "</LINE>" + Environment.NewLine;
            }

            return xmlstr;
        }

        private XmlDocument CheckNonMatchesXmlForDuplicates(String xmlstr)
        {
            xmlstr = xmlDeclaration + Environment.NewLine + "<ROOT>" + Environment.NewLine + xmlstr + Environment.NewLine + "</ROOT>";
            xmlstr = xmlstr.Replace("&", "&amp;");

            XmlDocument xdoc = new XmlDocument();
            xdoc.LoadXml(xmlstr);

            ArrayList caseArr = new ArrayList();
            XmlNodeList xn = xdoc.SelectNodes("//Code");
            foreach (XmlNode xe in xn)
            {
                if (xe.InnerText == "A0")
                {
                    String ccasestr = xe.ParentNode.SelectSingleNode("./CanLII_Case").InnerText.Trim();
                    String datestr = xe.ParentNode.SelectSingleNode("./Judgment_Date").InnerText.Trim();

                    //# check for duplicates
                    if (caseArr.Contains(ccasestr + "/" + datestr))
                    {
                        xe.InnerText = "A6";
                    }
                    else
                    {
                        caseArr.Add(ccasestr + "/" + datestr);
                    }
                }
            }

            //# now sort
            xdoc = this.LinqSort(xdoc);

            return xdoc;
        }

        private XmlDocument LinqSort(XmlDocument xdoc)
        {
            TextReader tr = new StringReader(xdoc.OuterXml);
            XPathDocument doc = new XPathDocument(tr);
            XPathNavigator nav = doc.CreateNavigator();
            XPathExpression exp = nav.Compile(@"ROOT/LINE");
            exp.AddSort("@sort", XmlSortOrder.Ascending, XmlCaseOrder.None, "", XmlDataType.Text);

            String newxml = xmlDeclaration + Environment.NewLine + "<ROOT>";

            //# add sorted nodes to xml string
            foreach (XPathNavigator xe in nav.Select(exp))
            {
                newxml = newxml + Environment.NewLine + xe.OuterXml + Environment.NewLine;
            }

            //# now close
            newxml = newxml + Environment.NewLine + "</ROOT>";

            //# load xdoc
            XmlDocument xdoc1 = new XmlDocument();
            newxml = Regex.Replace(newxml, "<LINE .*?>", "<LINE>");

            xdoc1.PreserveWhitespace = true;
            xdoc1.LoadXml(newxml);

            return xdoc1;
        }

        private void BuildHtmlNodeFromXml(XmlDocument xdoc)
        {
            String htmldoctype =
                @"<!DOCTYPE head PUBLIC ""-//W3C//DTD HTML 4.01//EN"" ""http://www.w3.org/TR/html4/strict.dtd"">"
                + Environment.NewLine;
            String headelem = this.GetHtmlHeader();

            //# get buttons

            int c = xdoc.SelectNodes("//Code[text()='A0']").Count;
            String a0html = this.GetHtmlCollapsibleHeader("A0", "A0 Cases (" + c.ToString() + ")");
            c = xdoc.SelectNodes("//Code[text()='A1']").Count;
            String a1html = this.GetHtmlCollapsibleHeader("A1", "A1 Cases (" + c.ToString() + ")");
            c = xdoc.SelectNodes("//Code[text()='A2']").Count;
            String a2html = this.GetHtmlCollapsibleHeader("A2", "A2 Cases (" + c.ToString() + ")");
            c = xdoc.SelectNodes("//Code[text()='A3']").Count;
            String a3html = this.GetHtmlCollapsibleHeader("A3", "A3 Cases (" + c.ToString() + ")");
            c = xdoc.SelectNodes("//Code[text()='A4']").Count;
            String a4html = this.GetHtmlCollapsibleHeader("A4", "A4 Cases (" + c.ToString() + ")");
            c = xdoc.SelectNodes("//Code[text()='A5']").Count;
            String a5html = this.GetHtmlCollapsibleHeader("A5", "A5 Cases (" + c.ToString() + ")");
            c = xdoc.SelectNodes("//Code[text()='A6']").Count;
            String a6html = this.GetHtmlCollapsibleHeader("A6", "A6 Cases (" + c.ToString() + ")");   // S
            
            //# assemble header
            String bodyheader = this.GetCodeReference();
            htmlstr = htmldoctype + Environment.NewLine +
                              "<html>" + Environment.NewLine +
                              headelem + Environment.NewLine +
                              "<body>" + Environment.NewLine +
                              "<div class=\"container\">" + Environment.NewLine +
                              "<h2>Canlii/CCDB Comparison Research Data</h2>" + Environment.NewLine +
                              bodyheader + Environment.NewLine +
                              a0html + Environment.NewLine +
                              //a0dhtml + Environment.NewLine +
                              a1html + Environment.NewLine +
                              a2html + Environment.NewLine +
                              a3html + Environment.NewLine +
                              a4html + Environment.NewLine +
                              a5html + Environment.NewLine +
                              a6html + Environment.NewLine;

            //# build cases
            XmlNodeList xn = xdoc.SelectNodes("//Code");
            int i = 1; // all lines - there is a header
            int a = 0; // a0 only (for button link)

            //# create divs for Code classes
            String a0text = Environment.NewLine + "<div id=\"A0\" class=\"collapse\">" + Environment.NewLine + "<h3>A0: Cases Not Matched - Possible Matches Included</h3>";
            String a1text = Environment.NewLine + "<div id=\"A1\" class=\"collapse\">" + Environment.NewLine + "<h3>A1 Stub Cases</h3>";
            String a2text = Environment.NewLine + "<div id=\"A2\" class=\"collapse\">" + Environment.NewLine + "<h3>A2 MultiMatch Cases - Links Included</h3>";
            String a3text = Environment.NewLine + "<div id=\"A3\" class=\"collapse\">" + Environment.NewLine + "<h3>A3 Cases - In CCDB with Full Text (Matched on Style of Cause, Judgment Date and Court)</h3>";
            String a4text = Environment.NewLine + "<div id=\"A4\" class=\"collapse\">" + Environment.NewLine + "<h3>A4 Cases - In CCDB with Full Text (Matched on Modified Style of Cause, Judgment Date and Court)</h3>";
            String a5text = Environment.NewLine + "<div id=\"A5\" class=\"collapse\">" + Environment.NewLine + "<h3>A5 Cases - In CCDB with Full Text (Matched on Neutral Cite)</h3>";
            String a6text = Environment.NewLine + "<div id=\"A6\" class=\"collapse\">" + Environment.NewLine + "<h3>A6 Duplicate Cases: Ignore</h3>";
                        
            foreach (XmlNode xe in xn)
            {
                i++;
                String ccasestr = xe.ParentNode.SelectSingleNode("./CanLII_Case").InnerText.Trim();
                String searchstr = xe.ParentNode.SelectSingleNode("./Search_Term").InnerText.Trim();
                String ccdbnums = String.Empty;
                ccdbnums = xe.ParentNode.SelectSingleNode("./Ccdbnum").InnerText.Trim();

                //# cleanup Ont. Arb. court
                searchstr = searchstr.Replace("ON LA", "Ont. Arb.").Replace("O.N. L.A.", "Ont. Arb.");
                
                if (xe.InnerText == "A0")
                {
                    String judgmdate = xe.ParentNode.SelectSingleNode("./Judgment_Date").InnerText.Trim();
                    String court = xe.ParentNode.SelectSingleNode("./Court").InnerText.Trim();
                    
                    //# cleanup Ont. Arb. court
                    if (court.Trim() == "ON LA") { court = "Ont. Arb."; }
                    else if (court.Trim() == "O.N. L.A.") { court = "Ont. Arb."; }
                    
                    String SqlStr = "SELECT * FROM CASES " +
                            "INNER JOIN CASE_CITATION ON CASES.CASE_NUMBER=CASE_CITATION.CASE_NUMBER " +
                            "INNER JOIN LOOKUP_COURT ON CASES.COURT_CODE=LOOKUP_COURT.COURT_CODE " +
                            "INNER JOIN LOOKUP_REFERENCE ON CASE_CITATION.REFERENCE_CODE=LOOKUP_REFERENCE.REFERENCE_CODE " +
                            "WHERE JUDGMENT_DATE = DATE '" + judgmdate +
                            "' AND COURT_NAME='" + court + "'";
                    DataSet ds = new DataSet();
                    dataConReadOracle(SqlStr, "tbl", ds, ConnStr);

                    String[] strarr = this.CreateLinkDivs(ds, a, judgmdate, court);
                    String linktext = strarr[0];
                    String b = strarr[1];
                    String collapsaiblelinksheader = this.GetHtmlCollapsibleA0refs(b, a);
                    
                    a0text = a0text + this.GetHtmlCaseLine(ccasestr, searchstr, ccdbnums) + Environment.NewLine +
                             collapsaiblelinksheader + Environment.NewLine + linktext;

                    a++;
                }
                else if (xe.InnerText == "A1")
                {
                    a1text = a1text + this.GetHtmlCaseLine(ccasestr, searchstr, ccdbnums);
                }
                else if (xe.InnerText == "A2")
                {
                    a2text = a2text + this.GetHtmlCaseLine(ccasestr, searchstr, ccdbnums);
                }
                else if (xe.InnerText == "A3")
                {
                    a3text = a3text + this.GetHtmlCaseLine(ccasestr, searchstr, ccdbnums);
                }
                else if (xe.InnerText == "A4")
                {
                    a4text = a4text + this.GetHtmlCaseLine(ccasestr, searchstr, ccdbnums);
                }
                else if (xe.InnerText == "A5")
                {
                    a5text = a5text + this.GetHtmlCaseLine(ccasestr, searchstr, ccdbnums);
                }
                else if (xe.InnerText == "A6")
                {
                    searchstr = "Duplicate, not searched";
                    a6text = a6text + this.GetHtmlCaseLine(ccasestr, searchstr, ccdbnums);
                }
            }

            htmlstr = htmlstr +
                      a0text + "</div>" + Environment.NewLine +
                      a1text + "</div>" + Environment.NewLine +
                      a2text + "</div>" + Environment.NewLine +
                      a3text + "</div>" + Environment.NewLine +
                      a4text + "</div>" + Environment.NewLine +
                      a5text + "</div>" + Environment.NewLine +
                      a6text + "</div>" + Environment.NewLine +

                      "</div>" + Environment.NewLine +
                      "</body>" + Environment.NewLine +
                      "</html>" + Environment.NewLine;
        }

        //# https://www.w3schools.com/howto/howto_js_collapsible.asp
        private String GetHtmlHeader()
        {
            String header = "<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">" + Environment.NewLine +
                        "<link rel=\"stylesheet\" href=\"https://maxcdn.bootstrapcdn.com/bootstrap/3.4.1/css/bootstrap.min.css\">" +
                        Environment.NewLine +
                        "<script src=\"https://ajax.googleapis.com/ajax/libs/jquery/3.5.1/jquery.min.js\"></script>" +
                        Environment.NewLine +
                        "<script src=\"https://maxcdn.bootstrapcdn.com/bootstrap/3.4.1/js/bootstrap.min.js\"></script>";
            return header;
        }

        private String GetHtmlCaseLine(String ccasestr, String searchstr, String ccdbnums)
        {
            String caseline = String.Empty;

            //# get ccdbnums
            if (ccdbnums == String.Empty)
            {
                caseline = Environment.NewLine + "<p/><i>" + ccasestr + ".</i> (Searched: " + searchstr + ")<br/>" + Environment.NewLine;
                if (caseline.Contains("(Searched: Duplicate, not searched)")) 
                {
                    caseline = caseline.Replace("(Searched: Duplicate, not searched)", String.Empty).Trim(); 
                }
            }
            else if (!(ccdbnums.Contains(";")))
            {
                String ccdblink = "<a href=\"" + ccdburl + ccdbnums + "\" target=\"_blank\">" + ccdbnums + "</a>" + Environment.NewLine;
                caseline = Environment.NewLine + ccdblink + "<br/><i>" + ccasestr + ".</i><br/>&nbsp;&nbsp;&nbsp;&nbsp;(Searched: " +
                            searchstr + ")<p/>" + Environment.NewLine;
            }
            else
            {
                String ccdblink = String.Empty;
                String[] ccdbnumsarr = ccdbnums.Split(';');
                int i = 0;
                foreach (String ccdbnum in ccdbnumsarr)
                {
                    i++;
                    if (i != ccdbnumsarr.Count())
                    {
                        ccdblink = ccdblink + "<a href=\"" + ccdburl + ccdbnum + "\" target=\"_blank\">" + ccdbnum + "</a>; " + Environment.NewLine;
                    }
                    else
                    {
                        ccdblink = ccdblink + "<a href=\"" + ccdburl + ccdbnum + "\" target=\"_blank\">" + ccdbnum + "</a>" + Environment.NewLine;
                    }
                }
                caseline = Environment.NewLine + ccdblink + "<i>" + ccasestr + ".</i> (Searched: " + searchstr + ")<br/>" + Environment.NewLine;
            }

            return caseline;
        }

        private String GetHtmlCollapsibleHeader(String id, String btext)
        {
            String collapseheader = String.Empty;
            if ( (id == "A0") | (id == "A1") | (id == "A2") )
            {
                collapseheader =
                    "<button type=\"button\" class=\"btn btn-info\" data-toggle=\"collapse\" style=\"background-color:green\" data-target=\"#" + id + "\">" + 
                    btext + "</button>";
            }
            else
            {
                collapseheader = "<button type=\"button\" class=\"btn btn-info\" data-toggle=\"collapse\" data-target=\"#" + id + "\">" + btext + "</button>";
            }

            return collapseheader;
        }

        private String GetHtmlCollapsibleA0refs(String b, int a)
        {
            String id = "A0_" + a.ToString();
            String collapseheader =
                    "<button type=\"button\" class=\"btn btn-info\" data-toggle=\"collapse\" data-target=\"#" + id + "\">" + b.ToString() + "</button>";

            return collapseheader;
        }

        private String[] CreateLinkDivs(DataSet ds, int a, String judgmdate, String court)
        {
            String linktext = String.Empty;
            ArrayList rccdbnumArr = new ArrayList();

            int b = 0;

            foreach (DataRow row in ds.Tables[0].Rows)
            {
                String rccdbnum = row["CASE_NUMBER"].ToString();

                if (!(rccdbnumArr.Contains(rccdbnum)))
                {
                    String rsoc = row["CLIC_PLAINTIFF"].ToString() + " " +
                                  row["CONNECTOR_IND"].ToString() + " " +
                                  row["CLIC_DEFENDANT"].ToString();

                    String rccdblink = "<a href=\"" + ccdburl + rccdbnum + "\" target=\"_blank\">" + rccdbnum + "</a>";
                    String rcaseline = Environment.NewLine + "&nbsp;&nbsp;&nbsp;&nbsp;" + rccdblink + "<i>&nbsp;&nbsp;" + rsoc +
                                      ".</i></p>" + Environment.NewLine;

                    linktext = linktext + rcaseline;
                    rccdbnumArr.Add(rccdbnum);

                    b++;
                }
            }

            linktext = Environment.NewLine + "<div id=\"A0_" + a.ToString() + "\" class=\"collapse\">" + Environment.NewLine + linktext + "</div>" +
                                              "<br/>" + "<hr/>";

            String[] strarr = { linktext, b.ToString() };

            return strarr;
        }
        
        private String GetCodeReference()
        {
            String cref = "<div>" +
                            "<table style=\"width:100%\">" +
                            "   <tr>" +
                            "       <th>Code</th>" +
                            "       <th>Explanation</th>" +
                            "   </tr>" +
                            "   <tr>" +
                            "       <th></th>" +
                            "       <th></th>" +
                            "   </tr>" +
                            "   <tr>" +
                            "       <td>A0</td>" +
                            "       <td>No match on neutral cite if provided " +
                                        "or on style of cause, judgment date and court.</td>" +
                            "   </tr>" +
                            "   <tr>" +
                            "       <td>A1</td>" +
                            "       <td>Stub: CCDB match but no full text files.</td>" +
                            "   </tr>" +
                                                        "   <tr>" +
                            "       <td>A2</td>" +
                            "       <td>Multiple Matches. Confirm that these are legitimate.</td>" +
                            "   </tr>" +
                            "   <tr>" +
                            "       <td>A3</td>" +
                            "       <td>Matched and full text available: Matched on " +
                                    "style of cause, judgment date and court.</td>" +
                            "   </tr>" +

                            "   <tr>" +
                            "       <td>A4</td>" +
                            "       <td>Matched and full text available: Matched on " +
                                    "modified style of cause, judgment date and court.</td>" +
                            "   </tr>" +

                            "   <tr>" +
                            "       <td>A5</td>" +
                            "       <td>Matched and full text available: Matched on neutral cite.</td>" +
                            "   </tr>" +

                            "   <tr>" +
                            "       <td>A6</td>" +
                            "       <td>Duplicates only of A0 entries (cases with no matches). Do not research.</td>" +
                            "   </tr>" +
                          "</table>" +
                          "</div>" +
                          "<div><p><hr/><p><p>Click button to show/hide cases by code</p></div>";

            return cref;
        }

    }
}
