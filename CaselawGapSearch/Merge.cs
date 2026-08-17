using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using System.IO;
using System.Xml;
using System.Collections;

namespace CaselawGapSearch
{
    public partial class Form1
    {

        //## Merge files run seperately *after* all individal courts .txt files are run and
        //##  xml files created. This code merges all A0 and A1 from the individual .xml files.
        //##


        //# global variables
        String xmlfolder = wfolder + @"\CasegapMerge";

        private void GetCaseGapXmlNodes()
        {
            //# create xml document and root
            XmlDocument xdocmerged = this.GetXdocWithRoot();
            XmlNode root = xdocmerged.SelectSingleNode("//ROOT");

            //# create a list for duplicates
            ArrayList dupeArr = new ArrayList();

            //# get files
            String[] dirs = Directory.GetFiles(xmlfolder, "*.xml");
            foreach (String xfile in dirs)
            {
                if (!(xfile.Contains("MERGED")))
                {
                    //# Get entries (LINE)
                    XmlDocument xdocxfile = this.GetLineXml(xfile);
                    XmlNodeList xnlines = xdocxfile.SelectNodes("//LINE");

                    foreach (XmlNode xeline in xnlines)
                    {
                        //# test for duplicates
                        if (!(dupeArr.Contains(xeline.OuterXml)))
                        {
                            //# get code
                            String code = xeline.SelectSingleNode("Code").InnerText.Trim();

                            //# Create a new node that can be imported into new xdoc
                            XmlNode xelineimported = xdocmerged.ImportNode(xeline, true);

                            if (code == "A0")
                            {
                                root.PrependChild(xelineimported);
                            }
                            else if (code == "A1")
                            {
                                root.AppendChild(xelineimported);
                            }

                            //# add to dedupe list
                            dupeArr.Add(xeline.OuterXml);
                        }
                    }
                }
            }

            //# Write file and prompt user
            this.WriteMergedFile(xdocmerged);

            MessageBox.Show("done!");
        }

        private String GetDateTimeString()
        {
            DateTime datetimenow = DateTime.Now;
            String datetimestr = datetimenow.ToString("yyyy-MM-dd-HH-mm-ss");
            return datetimestr;
        }

        private void WriteMergedFile(XmlDocument xdoc)
        {
            //# Write file and prompt user
            String datetimestr = this.GetDateTimeString();
            xdoc.Save(xmlfolder + "/MERGED-" + datetimestr + ".xml");
        }

        private XmlDocument GetXdocWithRoot()
        {
            XmlDocument xdocmerged = new XmlDocument();
            xdocmerged.PreserveWhitespace = true;
            String xdocstr = xmlDeclaration;
            xdocstr = xdocstr + "<ROOT>" + Environment.NewLine;
            xdocstr = xdocstr + "</ROOT>" + Environment.NewLine;
            xdocmerged.LoadXml(xdocstr);

            return xdocmerged;
        }

        private XmlDocument GetLineXml(String xfile)
        {
            XmlDocument xdocxfile = new XmlDocument();
            xdocxfile.PreserveWhitespace = true;
            xdocxfile.Load(xfile);

            return xdocxfile;
        }
                          
    }
}
