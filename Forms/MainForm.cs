using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Parqueo.Helpers;
using Parqueo.Services;

namespace Parqueo.Forms
{
    public class MainForm : Form
    {
        private readonly ParkingSimulationService _service = new();
        private readonly System.Windows.Forms.Timer _simTimer = new();
        private Dictionary<string, Bitmap> _carAssets = new();

        private DoubleBufferedPanel _canvas = null!;
        private Label _lblBannerStatus = null!;
        private Label _lblTotal = null!;
        private Label _lblAvailable = null!;
        private Label _lblOccupied = null!;
        private Label _lblEntries = null!;
        private Label _lblExits = null!;
        private Label _lblLightText = null!;
        private Label _lblLog = null!;
        private Button _btnAuto = null!;

        public MainForm()
        {
            Text = "Simulación de Parqueo Automatizado — Control de Cupos y Semáforo";
            ClientSize = new Size(1060, 650);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            BackColor = Color.FromArgb(15, 23, 42);
            Font = new Font("Segoe UI", 9.5F, FontStyle.Regular);
            DoubleBuffered = true;

            _carAssets = AssetGenerator.EnsureAndLoadCarAssets();
            BuildLayout();

            _simTimer.Interval = 30;
            _simTimer.Tick += (_, _) =>
            {
                _service.Step();
                UpdateDashboard();
                _canvas.Invalidate();
            };

            Load += (_, _) =>
            {
                _service.TryEnterVehicle();
                UpdateDashboard();
                _simTimer.Start();
            };

            FormClosing += (_, _) =>
            {
                _simTimer.Stop();
                _simTimer.Dispose();
                foreach (var bmp in _carAssets.Values)
                {
                    bmp.Dispose();
                }
                _carAssets.Clear();
            };
        }

        private void BuildLayout()
        {
            var header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 64,
                BackColor = Color.FromArgb(30, 41, 59)
            };
            Controls.Add(header);

            var lblTitle = new Label
            {
                Text = "🅿️ SIMULACIÓN DE PARQUEO AUTOMATIZADO",
                Font = new Font("Segoe UI", 14.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(56, 189, 248),
                AutoSize = true,
                Location = new Point(20, 18)
            };
            header.Controls.Add(lblTitle);

            _lblBannerStatus = new Label
            {
                Text = "● ACCESO DISPONIBLE",
                Font = new Font("Segoe UI", 10.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(74, 222, 128),
                AutoSize = true,
                Location = new Point(770, 21)
            };
            header.Controls.Add(_lblBannerStatus);

            _canvas = new DoubleBufferedPanel
            {
                Location = new Point(20, 82),
                Size = new Size(740, 548),
                BackColor = Color.FromArgb(38, 45, 58)
            };
            _canvas.Paint += Canvas_Paint;
            Controls.Add(_canvas);

            var sidePanel = new Panel
            {
                Location = new Point(776, 82),
                Size = new Size(264, 548),
                BackColor = Color.FromArgb(30, 41, 59),
                Padding = new Padding(14)
            };
            Controls.Add(sidePanel);

            var lblCtrlTitle = new Label
            {
                Text = "CONTROL DE CUPOS",
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = true,
                Location = new Point(16, 14)
            };
            sidePanel.Controls.Add(lblCtrlTitle);

            _lblTotal = AddMetricRow(sidePanel, "Capacidad Total:", "8", 48, Color.FromArgb(226, 232, 240));
            _lblAvailable = AddMetricRow(sidePanel, "Cupos Disponibles:", "8", 80, Color.FromArgb(74, 222, 128));
            _lblOccupied = AddMetricRow(sidePanel, "Cupos Ocupados:", "0", 112, Color.FromArgb(248, 113, 113));
            _lblEntries = AddMetricRow(sidePanel, "Total Ingresos:", "0", 144, Color.FromArgb(56, 189, 248));
            _lblExits = AddMetricRow(sidePanel, "Total Salidas:", "0", 176, Color.FromArgb(250, 204, 21));

            _lblLightText = new Label
            {
                Text = "Semáforo: VERDE (Paso libre)",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = Color.FromArgb(74, 222, 128),
                Location = new Point(16, 214),
                Size = new Size(232, 26)
            };
            sidePanel.Controls.Add(_lblLightText);

            var btnEnter = CreateActionButton("🚗 Ingresar Vehículo", 252, Color.FromArgb(37, 99, 235));
            btnEnter.Click += (_, _) =>
            {
                _service.TryEnterVehicle();
                UpdateDashboard();
                _canvas.Invalidate();
            };
            sidePanel.Controls.Add(btnEnter);

            var btnExit = CreateActionButton("↩ Retirar Vehículo", 304, Color.FromArgb(14, 116, 144));
            btnExit.Click += (_, _) =>
            {
                _service.TryExitOldestVehicle();
                UpdateDashboard();
                _canvas.Invalidate();
            };
            sidePanel.Controls.Add(btnExit);

            _btnAuto = CreateActionButton("⏸ Pausar Modo Automático", 356, Color.FromArgb(217, 119, 6));
            _btnAuto.Click += (_, _) =>
            {
                _service.AutoMode = !_service.AutoMode;
                _btnAuto.Text = _service.AutoMode ? "⏸ Pausar Modo Automático" : "▶ Activar Modo Automático";
                _btnAuto.BackColor = _service.AutoMode ? Color.FromArgb(217, 119, 6) : Color.FromArgb(22, 163, 74);
            };
            sidePanel.Controls.Add(_btnAuto);

            var btnReset = CreateActionButton("🔄 Reiniciar Simulación", 408, Color.FromArgb(71, 85, 105));
            btnReset.Click += (_, _) =>
            {
                _service.Reset();
                UpdateDashboard();
                _canvas.Invalidate();
            };
            sidePanel.Controls.Add(btnReset);

            _lblLog = new Label
            {
                Text = "Sistema iniciado.",
                Font = new Font("Segoe UI", 8.8F, FontStyle.Italic),
                ForeColor = Color.FromArgb(148, 163, 184),
                Location = new Point(16, 466),
                Size = new Size(232, 68)
            };
            sidePanel.Controls.Add(_lblLog);
        }

        private static Label AddMetricRow(Panel parent, string caption, string initialValue, int y, Color valColor)
        {
            var lblCap = new Label
            {
                Text = caption,
                Font = new Font("Segoe UI", 9.5F),
                ForeColor = Color.FromArgb(203, 213, 225),
                AutoSize = true,
                Location = new Point(16, y)
            };
            parent.Controls.Add(lblCap);

            var lblVal = new Label
            {
                Text = initialValue,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = valColor,
                AutoSize = true,
                Location = new Point(195, y - 1)
            };
            parent.Controls.Add(lblVal);
            return lblVal;
        }

        private static Button CreateActionButton(string text, int y, Color bg)
        {
            var btn = new Button
            {
                Text = text,
                Location = new Point(16, y),
                Size = new Size(232, 42),
                BackColor = bg,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.8F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            return btn;
        }

        private void UpdateDashboard()
        {
            _lblTotal.Text = _service.TotalCapacity.ToString();
            _lblAvailable.Text = _service.AvailableCount.ToString();
            _lblOccupied.Text = _service.OccupiedCount.ToString();
            _lblEntries.Text = _service.TotalEntries.ToString();
            _lblExits.Text = _service.TotalExits.ToString();
            _lblLog.Text = _service.LastEventMessage;

            switch (_service.TrafficLight)
            {
                case TrafficLightState.Green:
                    _lblLightText.Text = "Semáforo: VERDE (Paso libre)";
                    _lblLightText.ForeColor = Color.FromArgb(74, 222, 128);
                    _lblBannerStatus.Text = $"● ACCESO DISPONIBLE ({_service.AvailableCount} libres)";
                    _lblBannerStatus.ForeColor = Color.FromArgb(74, 222, 128);
                    break;
                case TrafficLightState.Yellow:
                    _lblLightText.Text = "Semáforo: AMARILLO (Accediendo)";
                    _lblLightText.ForeColor = Color.FromArgb(250, 204, 21);
                    _lblBannerStatus.Text = "● VEHÍCULO EN ACCESO";
                    _lblBannerStatus.ForeColor = Color.FromArgb(250, 204, 21);
                    break;
                case TrafficLightState.Red:
                    _lblLightText.Text = "Semáforo: ROJO (Parqueo lleno)";
                    _lblLightText.ForeColor = Color.FromArgb(248, 113, 113);
                    _lblBannerStatus.Text = "● PARQUEO LLENO (0 libres)";
                    _lblBannerStatus.ForeColor = Color.FromArgb(248, 113, 113);
                    break;
            }
        }

        private void Canvas_Paint(object? sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            // Áreas verdes / bordes
            using (var grass = new SolidBrush(Color.FromArgb(22, 101, 52)))
            {
                g.FillRectangle(grass, 0, 0, _canvas.Width, 38);
                g.FillRectangle(grass, 0, _canvas.Height - 34, _canvas.Width, 34);
                g.FillRectangle(grass, 0, 38, 130, 175);
                g.FillRectangle(grass, 0, 340, 130, 174);
            }

            // Carril principal horizontal
            using (var lane = new SolidBrush(Color.FromArgb(51, 65, 85)))
            {
                g.FillRectangle(lane, 0, 214, _canvas.Width, 126);
            }

            // Línea discontinua amarilla del carril
            using (var dashPen = new Pen(Color.FromArgb(250, 204, 21), 3))
            {
                dashPen.DashPattern = new float[] { 10, 8 };
                g.DrawLine(dashPen, 165, ParkingSimulationService.LaneCenterY, _canvas.Width - 20, ParkingSimulationService.LaneCenterY);
            }

            // Etiquetas ENTRADA / SALIDA
            using (var lblFont = new Font("Segoe UI", 9F, FontStyle.Bold))
            using (var whiteBrush = new SolidBrush(Color.FromArgb(226, 232, 240)))
            {
                g.DrawString("ENTRADA ➔", lblFont, whiteBrush, 14, 224);
                g.DrawString("SALIDA ➔", lblFont, whiteBrush, _canvas.Width - 82, 224);
            }

            // Plazas de estacionamiento (P1 - P8)
            using (var bayPen = new Pen(Color.FromArgb(226, 232, 240), 2.5f))
            using (var codeFont = new Font("Segoe UI", 10F, FontStyle.Bold))
            {
                foreach (var spot in _service.Spots)
                {
                    Color fill = spot.IsOccupied ? Color.FromArgb(45, 239, 68, 68) : Color.FromArgb(35, 34, 197, 94);
                    using (var bayFill = new SolidBrush(fill))
                    {
                        g.FillRectangle(bayFill, spot.Bounds);
                    }
                    g.DrawRectangle(bayPen, spot.Bounds);

                    // Indicador LED por plaza
                    Color ledColor = spot.IsOccupied ? Color.FromArgb(239, 68, 68) : Color.FromArgb(34, 197, 94);
                    int ledY = spot.IsTopRow ? spot.Bounds.Top - 16 : spot.Bounds.Bottom + 6;
                    using (var ledBrush = new SolidBrush(ledColor))
                    {
                        g.FillEllipse(ledBrush, spot.Bounds.X + spot.Bounds.Width / 2 - 6, ledY, 12, 12);
                    }

                    using (var txtBrush = new SolidBrush(Color.FromArgb(203, 213, 225)))
                    {
                        g.DrawString(spot.Code, codeFont, txtBrush, spot.Bounds.X + 8, spot.Bounds.Y + 6);
                    }
                }
            }

            // Caseta y barrera animada de entrada
            using (var boothBrush = new SolidBrush(Color.FromArgb(30, 64, 175)))
            {
                g.FillRectangle(boothBrush, 118, 168, 36, 42);
            }
            // Brazo de barrera pivotando desde (148, 214)
            var stateGate = g.Save();
            g.TranslateTransform(ParkingSimulationService.GateX, 214);
            g.RotateTransform(-_service.BarrierAngle);
            using (var barPen = new Pen(Color.FromArgb(239, 68, 68), 6))
            {
                g.DrawLine(barPen, 0, 0, 0, 116);
            }
            using (var stripePen = new Pen(Color.White, 6))
            {
                stripePen.DashPattern = new float[] { 2, 2 };
                g.DrawLine(stripePen, 0, 0, 0, 116);
            }
            g.Restore(stateGate);

            // Semáforo de acceso (Rojo / Amarillo / Verde)
            DrawTrafficLight(g, 74, 130);

            // Dibujar vehículos animados
            foreach (var v in _service.Vehicles)
            {
                if (_carAssets.TryGetValue(v.SpriteKey, out var bmp))
                {
                    var st = g.Save();
                    g.TranslateTransform(v.X, v.Y);
                    g.RotateTransform(v.AngleDegrees);
                    g.DrawImage(bmp, -bmp.Width / 2f, -bmp.Height / 2f, bmp.Width, bmp.Height);
                    g.Restore(st);
                }
            }
        }

        private void DrawTrafficLight(Graphics g, int x, int y)
        {
            using (var box = new SolidBrush(Color.FromArgb(15, 23, 42)))
            using (var border = new Pen(Color.FromArgb(100, 116, 139), 2))
            {
                g.FillRectangle(box, x, y, 32, 76);
                g.DrawRectangle(border, x, y, 32, 76);
            }

            Color red = _service.TrafficLight == TrafficLightState.Red ? Color.FromArgb(239, 68, 68) : Color.FromArgb(69, 26, 26);
            Color yellow = _service.TrafficLight == TrafficLightState.Yellow ? Color.FromArgb(250, 204, 21) : Color.FromArgb(66, 56, 18);
            Color green = _service.TrafficLight == TrafficLightState.Green ? Color.FromArgb(34, 197, 94) : Color.FromArgb(20, 62, 36);

            using var brRed = new SolidBrush(red);
            using var brYel = new SolidBrush(yellow);
            using var brGrn = new SolidBrush(green);

            g.FillEllipse(brRed, x + 7, y + 6, 18, 18);
            g.FillEllipse(brYel, x + 7, y + 29, 18, 18);
            g.FillEllipse(brGrn, x + 7, y + 52, 18, 18);
        }
    }

    internal sealed class DoubleBufferedPanel : Panel
    {
        public DoubleBufferedPanel()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
        }
    }
}
