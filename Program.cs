using System;
using System.Drawing;
using System.Windows.Forms;
using NAudio.CoreAudioApi;

namespace AudioChannelMeter;

static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new MeterForm());
    }
}

public class MeterForm : Form
{
    private readonly MMDeviceEnumerator _enumerator = new();
    private MMDevice? _device;
    private readonly System.Windows.Forms.Timer _timer = new();
    private readonly Label _deviceLabel = new();
    private readonly FlowLayoutPanel _metersPanel = new();
    private ProgressBar[] _bars = Array.Empty<ProgressBar>();
    private Label[] _valueLabels = Array.Empty<Label>();
    private int _lastChannelCount = 0;

    private static readonly string[] ChannelNames8 =
        { "FL", "FR", "FC", "LFE", "BL", "BR", "SL", "SR" };

    public MeterForm()
    {
        Text = "Windows Audio Channel Meter";
        Size = new Size(560, 400);
        MinimumSize = new Size(400, 300);
        BackColor = Color.FromArgb(24, 24, 24);
        ForeColor = Color.White;

        _deviceLabel.Dock = DockStyle.Top;
        _deviceLabel.Height = 36;
        _deviceLabel.TextAlign = ContentAlignment.MiddleLeft;
        _deviceLabel.Padding = new Padding(12, 0, 12, 0);
        _deviceLabel.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
        Controls.Add(_deviceLabel);

        _metersPanel.Dock = DockStyle.Fill;
        _metersPanel.Padding = new Padding(12);
        _metersPanel.AutoScroll = true;
        Controls.Add(_metersPanel);
        _metersPanel.BringToFront();

        LoadDefaultDevice();

        _timer.Interval = 33;
        _timer.Tick += UpdateMeters;
        _timer.Start();
    }

    private void LoadDefaultDevice()
    {
        try
        {
            _device?.Dispose();
            _device = _enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
            int chCount = _device.AudioMeterInformation.PeakValues.Count;
            _deviceLabel.Text = $"Primary Device: {_device.FriendlyName} ({chCount} ch)";
            BuildChannelUI(chCount);
            _lastChannelCount = chCount;
        }
        catch (Exception ex)
        {
            _deviceLabel.Text = $"Audio error: {ex.Message}";
        }
    }

    private void BuildChannelUI(int count)
    {
        _metersPanel.Controls.Clear();
        _bars = new ProgressBar[count];
        _valueLabels = new Label[count];

        for (int i = 0; i < count; i++)
        {
            string name = (count <= 8 && i < ChannelNames8.Length)
                ? ChannelNames8[i]
                : $"Ch {i + 1}";

            var row = new Panel { Width = _metersPanel.ClientSize.Width - 36, Height = 30, Anchor = AnchorStyles.Left | AnchorStyles.Right };

            var lblName = new Label
            {
                Text = name,
                Width = 45,
                Dock = DockStyle.Left,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Consolas", 9.5f, FontStyle.Bold)
            };

            var bar = new ProgressBar
            {
                Minimum = 0,
                Maximum = 1000,
                Dock = DockStyle.Fill,
                Margin = new Padding(4)
            };

            var lblVal = new Label
            {
                Text = "-inf dB",
                Width = 72,
                Dock = DockStyle.Right,
                TextAlign = ContentAlignment.MiddleRight,
                Font = new Font("Consolas", 9f)
            };

            row.Controls.Add(bar);
            row.Controls.Add(lblName);
            row.Controls.Add(lblVal);
            _metersPanel.Controls.Add(row);

            _bars[i] = bar;
            _valueLabels[i] = lblVal;
        }
    }

    private void UpdateMeters(object? sender, EventArgs e)
    {
        if (_device == null) return;

        try
        {
            var peaks = _device.AudioMeterInformation.PeakValues;
            if (peaks.Count != _lastChannelCount)
            {
                LoadDefaultDevice();
                return;
            }

            for (int i = 0; i < peaks.Count; i++)
            {
                float peak = Math.Clamp(peaks[i], 0f, 1f);
                _bars[i].Value = (int)(peak * 1000);
                double db = peak > 0.00001f ? 20.0 * Math.Log10(peak) : -100.0;
                _valueLabels[i].Text = db <= -60 ? "-inf dB" : $"{db,5:0.0} dB";
            }
        }
        catch
        {
            LoadDefaultDevice();
        }
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _timer.Stop();
        _device?.Dispose();
        _enumerator.Dispose();
        base.OnFormClosed(e);
    }
}
