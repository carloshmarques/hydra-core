using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Hydra.Kernel
{
    public sealed class KittScannerBar : Control
    {
        private readonly Timer _animTimer;
        private float _position = 0f;
        private int _direction = 1;
        private bool _isScanning = false;

        public Color ScannerColor { get; set; } = Color.FromArgb(95, 195, 225);

        public KittScannerBar()
        {
            this.SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);

            this.Height = 3;
            this.BackColor = Color.Black;

            _animTimer = new Timer { Interval = 24 };
            _animTimer.Tick += (s, e) =>
            {
                _position += 0.035f * _direction;
                if (_position >= 1f)
                {
                    _position = 1f;
                    _direction = -1;
                }
                else if (_position <= 0f)
                {
                    _position = 0f;
                    _direction = 1;
                }
                this.Invalidate();
            };
        }

        public void StartPulse()
        {
            if (_isScanning) return;
            _isScanning = true;
            _animTimer.Start();
            this.Invalidate();
        }

        public void StopPulse()
        {
            _isScanning = false;
            _animTimer.Stop();
            this.Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.Clear(Color.Black);

            // Linha base ultra-fina
            using (var basePen = new Pen(Color.FromArgb(30, ScannerColor), 1))
            {
                e.Graphics.DrawLine(basePen, 0, this.Height / 2, this.Width, this.Height / 2);
            }

            if (!_isScanning || this.Width <= 10) return;

            int beamWidth = Math.Max(48, this.Width / 5);
            int centerX = (int)(_position * (this.Width - beamWidth)) + (beamWidth / 2);
            var rect = new Rectangle(centerX - (beamWidth / 2), 0, beamWidth, this.Height);

            using (var brush = new LinearGradientBrush(
                rect,
                Color.Transparent,
                ScannerColor,
                LinearGradientMode.Horizontal))
            {
                var blend = new ColorBlend
                {
                    Colors = new[] { Color.Transparent, ScannerColor, Color.White, ScannerColor, Color.Transparent },
                    Positions = new[] { 0.0f, 0.35f, 0.5f, 0.65f, 1.0f }
                };
                brush.InterpolationColors = blend;
                e.Graphics.FillRectangle(brush, rect);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _animTimer.Dispose();
            base.Dispose(disposing);
        }
    }
}
