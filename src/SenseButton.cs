using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace SenseIQ {
    // Native button semantics (keyboard activation, accessibility, focus), with
    // lightweight paint-only feedback and readable disabled state.
    sealed class SenseButton : Button {
        public Func<bool> AllowMotion;
        public bool Quiet;
        public Color HoverColor = Color.FromArgb(54, 57, 66);
        readonly Stopwatch clock = new Stopwatch();
        Timer animation;
        bool hovering, pressed;
        double amount, from, to;

        public SenseButton() {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        }
        void Fade(double target) {
            if (animation != null) animation.Stop();
            to = target;
            if (!Enabled || SystemInformation.HighContrast || !SystemInformation.IsMenuAnimationEnabled ||
                AllowMotion == null || !AllowMotion()) {
                amount = target; Invalidate(); return;
            }
            from = amount;
            clock.Restart();
            if (animation == null) {
                animation = new Timer { Interval = 20 };
                animation.Tick += (s,e) => {
                    double t = Math.Min(1, clock.Elapsed.TotalMilliseconds / 120.0);
                    if (AllowMotion == null || !AllowMotion()) t = 1;
                    double eased = 1 - Math.Pow(1 - t, 3);
                    amount = from + (to - from) * eased;
                    Invalidate();
                    if (t >= 1) { animation.Stop(); clock.Stop(); }
                };
            }
            animation.Start();
        }
        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hovering = true; Fade(1); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hovering = pressed = false; Fade(0); }
        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if(e.Button==MouseButtons.Left){ pressed=true; Invalidate(); } }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); pressed=false; Invalidate(); }
        protected override void OnEnabledChanged(EventArgs e) {
            base.OnEnabledChanged(e);
            if(animation!=null) animation.Stop();
            pressed=false; amount=Enabled&&hovering?1:0; Invalidate();
        }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); pressed=false; Invalidate(); }
        protected override void OnBackColorChanged(EventArgs e) { base.OnBackColorChanged(e); Invalidate(); }
        static Color Mix(Color a, Color b, double t) {
            return Color.FromArgb((int)(a.R+(b.R-a.R)*t),(int)(a.G+(b.G-a.G)*t),(int)(a.B+(b.B-a.B)*t));
        }
        protected override void OnPaint(PaintEventArgs e) {
            bool hc=SystemInformation.HighContrast;
            Color fill = hc?SystemColors.Control:Enabled?Mix(BackColor,HoverColor,amount):Color.FromArgb(37,39,46);
            Color ink = hc?(Enabled?SystemColors.ControlText:SystemColors.GrayText):Enabled?ForeColor:Color.FromArgb(146,150,163);
            if (pressed&&Enabled&&!hc) fill=Mix(fill,Color.Black,.12);
            using(var brush=new SolidBrush(fill)) e.Graphics.FillRectangle(brush,ClientRectangle);
            Rectangle r=Rectangle.Inflate(ClientRectangle,-1,-1);
            if(!Quiet||Focused||hc) using(var pen=new Pen(hc?SystemColors.WindowText:Focused&&Enabled?Color.FromArgb(193,179,255):Color.FromArgb(58,60,72),Focused&&Enabled?2:1))
                e.Graphics.DrawRectangle(pen,r.X,r.Y,Math.Max(0,r.Width-1),Math.Max(0,r.Height-1));
            Rectangle bounds=new Rectangle(Padding.Left+8,0,Math.Max(1,Width-Padding.Horizontal-16),Height);
            var flags=TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix;
            flags|=TextAlign==ContentAlignment.MiddleLeft?TextFormatFlags.Left:TextFormatFlags.HorizontalCenter;
            TextRenderer.DrawText(e.Graphics,Text,Font,bounds,ink,flags);
            if(Focused&&Enabled&&hc) ControlPaint.DrawFocusRectangle(e.Graphics,Rectangle.Inflate(ClientRectangle,-4,-4));
        }
        protected override void Dispose(bool disposing) {
            if(disposing&&animation!=null){animation.Stop();animation.Dispose();animation=null;}
            base.Dispose(disposing);
        }
    }
}
