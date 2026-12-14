using libplctag;
using libplctag.DataTypes;
using System;
using System.Reflection.Emit;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace OCS
{
    public partial class Form1 : Form
    {
        // Define PLC tags at the class level so they stay alive across timer ticks
        private Tag<DintPlcMapper, int> _partCountTag;
        private Tag<DintPlcMapper, int> _targetCountTag;
        private bool _isBusy = false; // Prevents overlapping reads if PLC responds slowly

        public Form1()
        {
            InitializeComponent();

            this.Load += Form1_Load;
            timer1.Tick += timer1_Tick;
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            // 1. Configure Read Tag (Network Publish = "Output" or "Input" in Sysmac Studio)
            _partCountTag = new Tag<DintPlcMapper, int>()
            {
                Name = "PartCount",
                Gateway = "192.168.250.1",
                Path = "1,0",
                PlcType = PlcType.Omron,
                Protocol = Protocol.ab_eip,
                Timeout = TimeSpan.FromSeconds(2)
            };

            // 2. Configure Read/Write Tag (Network Publish = "Input" in Sysmac Studio)
            _targetCountTag = new Tag<DintPlcMapper, int>()
            {
                Name = "TargetCount",
                Gateway = "192.168.250.1",
                Path = "1,0",
                PlcType = PlcType.Omron,
                Protocol = Protocol.ab_eip,
                Timeout = TimeSpan.FromSeconds(2)
            };

            // 3. Start polling the PLC
            timer1.Interval = 500;
            timer1.Start();
        }

        // Runs automatically every 500 ms to read data from the PLC
        private async void timer1_Tick(object sender, EventArgs e)
        {
            if (_isBusy) return;
            _isBusy = true;

            try
            {
                // Read asynchronously so the Windows Forms UI never freezes
                await _partCountTag.ReadAsync();
                label1.Text = $"Part Count: {_partCountTag.Value}";
            }
            catch (Exception ex)
            {
                label1.Text = $"PLC Offline / Error: {ex.Message}";
            }
            finally
            {
                _isBusy = false;
            }
        }

        // Runs when you click button1 to write a value to the PLC
        private async void button1_Click(object sender, EventArgs e)
        {
            try
            {
                _targetCountTag.Value = 500;
                await _targetCountTag.WriteAsync();
                MessageBox.Show("Successfully wrote 500 to TargetCount!");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Write failed: {ex.Message}");
            }
        }

        private void timer1_Tick_1(object sender, EventArgs e)
        {

        }

        private void label1_Click(object sender, EventArgs e)
        {

        }

        // Opens the eFloor Online Cartoning API test screen
        private void btnApiTest_Click(object sender, EventArgs e)
        {
            new CartoningTestForm().Show(this);
        }

    }
}
