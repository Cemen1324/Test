using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace newIELTS
{
    public partial class Main : Form
    {
        public Main()
        {
            InitializeComponent();
        }
        void formClosed(object sender, FormClosedEventArgs e)
        {
            this.Show();
        }
        private void button1_Click(object sender, EventArgs e)
        {
            grammarTest frm = new grammarTest();
            frm.FormClosed += formClosed;
            this.Hide();
            frm.Show();
        }

        private void button2_Click(object sender, EventArgs e)
        {
            
        }

        private void buttonInfo_Click(object sender, EventArgs e)
        {
            
        }

        private void buttonExit_Click(object sender, EventArgs e)
        {
            DialogResult res = MessageBox.Show("Вы точно хотите выйти?", "Выйти?", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (res == DialogResult.Yes)
            {
                this.Close();
                //Environment.Exit(0);
            }
        }

        private void Main_Load(object sender, EventArgs e)
        {

        }

        private void buttonTheory_Click(object sender, EventArgs e)
        {

        }

        private void buttonResources_Click(object sender, EventArgs e)
        {

        }
    }
}
