using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using BankSystem.Models;

namespace BankSystem
{
    public class MainForm : Form
    {
        private ListView lstAccounts;
        private DataGridView dgvHistory;
        private Button btnDeposit;
        private Button btnWithdraw;
        
        private List<Account> accounts;

        public MainForm()
        {
            InitializeComponent();
            InitializeData();
        }

        private void InitializeData()
        {
            accounts = new List<Account>
            {
                new SavingAccount("SAV-001", 10000m),
                new FixedAccount("FIX-001", 50000m)
            };

            RefreshAccountList();

            // ตรวจสอบการอัพเดตค่าใน TransactionHistory
            TransactionHistory.OnHistoryUpdated += RefreshHistoryTable;
        }

        private void InitializeComponent()
        {
            this.Text = "ระบบจัดการบัญชีธนาคาร (Bank Management System)";
            this.Size = new Size(800, 600);
            this.StartPosition = FormStartPosition.CenterScreen;

            var splitContainer = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Horizontal,
                SplitterDistance = 250
            };

            var topPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10) };
            var bottomPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10) };

            // ListView: รายการบัญชี
            lstAccounts = new ListView
            {
                View = View.Details,
                FullRowSelect = true,
                GridLines = true,
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 10)
            };
            lstAccounts.Columns.Add("หมายเลขบัญชี (Account No.)", 200);
            lstAccounts.Columns.Add("ประเภทบัญชี (Type)", 150);
            lstAccounts.Columns.Add("ยอดเงินคงเหลือ (Balance)", 150);

            var btnPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                Width = 140,
                FlowDirection = FlowDirection.TopDown,
                Padding = new Padding(10, 0, 0, 0)
            };

            btnDeposit = new Button { Text = "ฝากเงิน (Deposit)", Width = 120, Height = 45, BackColor = Color.LightGreen, Font = new Font("Segoe UI", 10) };
            btnWithdraw = new Button { Text = "ถอนเงิน (Withdraw)", Width = 120, Height = 45, BackColor = Color.LightCoral, Font = new Font("Segoe UI", 10), Margin = new Padding(3, 10, 3, 3) };

            btnDeposit.Click += BtnDeposit_Click;
            btnWithdraw.Click += BtnWithdraw_Click;

            btnPanel.Controls.Add(btnDeposit);
            btnPanel.Controls.Add(btnWithdraw);

            topPanel.Controls.Add(lstAccounts);
            topPanel.Controls.Add(btnPanel);

            // DataGridView: ประวัติการทำรายการ
            dgvHistory = new DataGridView
            {
                Dock = DockStyle.Fill,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                Font = new Font("Segoe UI", 10),
                BackgroundColor = Color.White
            };

            var lblHistory = new Label { Text = "ประวัติการทำรายการ (Transaction History)", Dock = DockStyle.Top, Font = new Font("Segoe UI", 12, FontStyle.Bold), Height = 30 };

            bottomPanel.Controls.Add(dgvHistory);
            bottomPanel.Controls.Add(lblHistory);

            splitContainer.Panel1.Controls.Add(topPanel);
            splitContainer.Panel2.Controls.Add(bottomPanel);

            this.Controls.Add(splitContainer);
        }

        private void RefreshAccountList()
        {
            lstAccounts.Items.Clear();
            foreach (var acc in accounts)
            {
                var typeStr = acc is SavingAccount ? "Saving (ออมทรัพย์)" : "Fixed (ฝากประจำ)";
                var item = new ListViewItem(acc.AccountNumber);
                item.SubItems.Add(typeStr);
                item.SubItems.Add(acc.Balance.ToString("N2"));
                
                item.Tag = acc;
                lstAccounts.Items.Add(item);
            }
        }

        private void RefreshHistoryTable()
        {
            if (InvokeRequired)
            {
                Invoke(new Action(RefreshHistoryTable));
                return;
            }

            dgvHistory.DataSource = null;
            dgvHistory.DataSource = TransactionHistory.GetHistory();
            
            if (dgvHistory.Columns["Timestamp"] != null) 
            {
                dgvHistory.Columns["Timestamp"].HeaderText = "วัน-เวลา";
                dgvHistory.Columns["Timestamp"].DefaultCellStyle.Format = "dd/MM/yyyy HH:mm:ss";
            }
            if (dgvHistory.Columns["AccountNumber"] != null) dgvHistory.Columns["AccountNumber"].HeaderText = "เลขบัญชี";
            if (dgvHistory.Columns["Type"] != null) dgvHistory.Columns["Type"].HeaderText = "ประเภทรายการ";
            if (dgvHistory.Columns["Amount"] != null) 
            {
                dgvHistory.Columns["Amount"].HeaderText = "จำนวนเงิน";
                dgvHistory.Columns["Amount"].DefaultCellStyle.Format = "N2";
            }
            if (dgvHistory.Columns["ResultBalance"] != null) 
            {
                dgvHistory.Columns["ResultBalance"].HeaderText = "ยอดคงเหลือ";
                dgvHistory.Columns["ResultBalance"].DefaultCellStyle.Format = "N2";
            }
        }

        private Account GetSelectedAccount()
        {
            if (lstAccounts.SelectedItems.Count == 0)
            {
                MessageBox.Show("กรุณาเลือกบัญชีที่ต้องการทำรายการก่อน", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return null;
            }
            return (Account)lstAccounts.SelectedItems[0].Tag;
        }

        private void BtnDeposit_Click(object sender, EventArgs e)
        {
            var acc = GetSelectedAccount();
            if (acc == null) return;

            decimal amount = PromptForAmount(string.Format("ฝากเงินเข้าบัญชี {0}", acc.AccountNumber));
            if (amount > 0)
            {
                try
                {
                    acc.Execute(amount); // ฝากเงิน
                    RefreshAccountList();
                    MessageBox.Show("ทำรายการฝากเงินสำเร็จ!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void BtnWithdraw_Click(object sender, EventArgs e)
        {
            var acc = GetSelectedAccount();
            if (acc == null) return;

            decimal amount = PromptForAmount(string.Format("ถอนเงินจากบัญชี {0}", acc.AccountNumber));
            if (amount > 0)
            {
                try
                {
                    acc.Withdraw(amount); // ถอนเงิน
                    RefreshAccountList();
                    MessageBox.Show("ทำรายการถอนเงินสำเร็จ!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private decimal PromptForAmount(string title)
        {
            Form prompt = new Form()
            {
                Width = 320,
                Height = 160,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                Text = title,
                StartPosition = FormStartPosition.CenterParent,
                MaximizeBox = false,
                MinimizeBox = false
            };
            Label textLabel = new Label() { Left = 20, Top = 25, Text = "ระบุจำนวนเงิน :", Width = 90, Font = new Font("Segoe UI", 10) };
            NumericUpDown inputBox = new NumericUpDown() 
            { 
                Left = 120, 
                Top = 22, 
                Width = 150, 
                Maximum = 100000000, 
                DecimalPlaces = 2,
                Font = new Font("Segoe UI", 10),
                ThousandsSeparator = true
            };
            Button confirmation = new Button() { Text = "ยืนยัน (OK)", Left = 170, Width = 100, Top = 70, DialogResult = DialogResult.OK, Font = new Font("Segoe UI", 10) };
            
            prompt.Controls.Add(textLabel);
            prompt.Controls.Add(inputBox);
            prompt.Controls.Add(confirmation);
            prompt.AcceptButton = confirmation;

            return prompt.ShowDialog() == DialogResult.OK ? inputBox.Value : 0;
        }
    }
}
