using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.Data;
using System.Diagnostics;

namespace CaselawGapSearch
{
    public partial class Form1 : Form
    {
        //## open two files and compare and check only new cases. If first file blank then check all cases.


        // ===========================================
        //# Global Variables and Constants
        // ===========================================


        //# ccdb oracle connection string
        // String ConnStr = "Data Source=tor-uatsql-g02;Initial Catalog=legis_data;Integrated Security=SSPI;";

        // User: ccdbro
        // Password: ccdbro
        // Host:ccdb.int.carswell.com    // changed 2019
        // Port:1523

        //String ConnStr = "Data Source=(DESCRIPTION="
        //      + "(ADDRESS_LIST=(ADDRESS=(PROTOCOL=TCP)(HOST=ccdb.int.carswell.com)(PORT=1523)))"
        //      + "(CONNECT_DATA=(SERVER=DEDICATED)(SERVICE_NAME=ccdb.prod)));"
        //      + "User Id=ccdbro;Password=ccdbro;";

        // changes to host, servicename and port in September 2025
        String ConnStr = "Data Source=(DESCRIPTION="
              + "(ADDRESS_LIST=(ADDRESS=(PROTOCOL=TCP)(HOST=oraprdccdb.int.carswell.com)(PORT=1521)))"
              + "(CONNECT_DATA=(SERVER=DEDICATED)(SERVICE_NAME=pdbp0934_1.int.thomsonreuters.com)));"
              + "User Id=ccdbro;Password=ccdbro;";


        //# working directory/file strings
        static String wfolder = @"\\intprod.thomsonreuters.com\store\CHO\IMP\public\Techsol\PD\Convert ME\CanLii Compare"; // prod
        String xmlDeclaration = @"<?xml version=""1.0"" encoding=""UTF-8""?>" + Environment.NewLine;
        String court = String.Empty;  //# make global - read from LexisNexis header information        

        // ===========================================
        //# Controls
        // ===========================================
        
        public Form1()
        {
            InitializeComponent();
            this.ProgressLabel(label1, wfolder);
        }
        
        private void Form1_Load(object sender, EventArgs e)
        {
        }
        
        private void button1_Click_1(object sender, EventArgs e)
        {
            //# notify users when done
            label1.Text = String.Empty;

            if (radioButton1.Checked)
            {
                this.CompareCanLiiFilesForNew();
                this.ProgressLabel(label1, "done!");
                label1.Left = (this.ClientSize.Width - label1.Size.Width) / 2;
            }
            else if (radioButton2.Checked)
            {
                this.CompareOMBFilesForNew();
                label1.Text = "done!";
                label1.Left = (this.ClientSize.Width - label1.Size.Width) / 2;
            }
        }

        private void button2_Click(object sender, EventArgs e)
        {
            Process.Start("explorer.exe", wfolder);
        }
                
        private void ProgressLabel(Label label, String ltext)
        {
            //# progress label
            label.Text = ltext;
            label.Left = (this.Width - label.Width) / 2;
            label.Update();
            label.Refresh();
            Application.DoEvents();
        }
        
        private void button3_Click(object sender, EventArgs e)
        {
            OpenFileDialog openFileDialog1 = new OpenFileDialog
            {
                InitialDirectory = wfolder,
                Title = "Browse Previous Court File",

                CheckFileExists = true,
                CheckPathExists = true,

                DefaultExt = "txt",

                Filter = "txt files (*.txt)|*.txt",
                FilterIndex = 2,
                RestoreDirectory = true,

                ReadOnlyChecked = true,
                ShowReadOnly = true
            };

            if (openFileDialog1.ShowDialog() == DialogResult.OK)
            {
                textBox1.Text = openFileDialog1.FileName;
            }  
        }

        private void button4_Click(object sender, EventArgs e)
        {
            OpenFileDialog openFileDialog2 = new OpenFileDialog
            {
                InitialDirectory = wfolder,
                Title = "Browse New Court File",

                CheckFileExists = true,
                CheckPathExists = true,

                DefaultExt = "txt",

                Filter = "txt files (*.txt)|*.txt",
                FilterIndex = 2,
                RestoreDirectory = true,

                ReadOnlyChecked = true,
                ShowReadOnly = true
            };

            if (openFileDialog2.ShowDialog() == DialogResult.OK)
            {
                textBox2.Text = openFileDialog2.FileName;
            }  
        }

        private void button5_Click(object sender, EventArgs e)
        {
            this.GetCaseGapXmlNodes();
        }
    }
}
