using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;

namespace paint
{
    public partial class Form1 : Form
    {
        
        class Shape
        {
            public string Type; 
            public Rectangle Bounds;
            public Color Color;
            public float Width;
        }

        Bitmap bmp;
        Graphics g;
        List<Shape> shapes = new List<Shape>(); 
        Shape selectedShape = null;

        Point startPoint;
        Point lastMousePos;
        bool isDrawing = false;
        int activeHandle = -1;

        Pen pen = new Pen(Color.Black, 5);
        Pen eraserPen = new Pen(Color.White, 20);
        string currentTool = "Pen";

        public Form1()
        {
            InitializeComponent();

            
            this.DoubleBuffered = true;

            bmp = new Bitmap(pictureBox1.Width, pictureBox1.Height);
            g = Graphics.FromImage(bmp);
            g.Clear(Color.White);

            
            comboBox1.Items.AddRange(new string[] { "Black", "Red", "Green", "Blue" });
            comboBox1.SelectedIndex = 0;
            comboBox1.SelectedIndexChanged += (s, e) =>
            {
                switch (comboBox1.SelectedIndex)
                {
                    case 0: pen.Color = Color.Black; break;
                    case 1: pen.Color = Color.Red; break;
                    case 2: pen.Color = Color.Green; break;
                    case 3: pen.Color = Color.Blue; break;
                }
                
                if (selectedShape != null)
                {
                    selectedShape.Color = pen.Color;
                    pictureBox1.Invalidate();
                }
            };

            
            comboBox2.Items.AddRange(new string[] { "Pen", "Rectangle", "Ellipse", "Eraser", "Select" });
            comboBox2.SelectedIndex = 0;
            comboBox2.SelectedIndexChanged += (s, e) =>
            {
                currentTool = comboBox2.SelectedItem.ToString();
                if (currentTool == "Pen" || currentTool == "Eraser")
                {
                    selectedShape = null;
                    pictureBox1.Invalidate();
                }
            };

            
            trackBar1.Scroll += (s, e) =>
            {
                pen.Width = trackBar1.Value;
                label1.Text = "Bold: " + trackBar1.Value.ToString();
                
                if (selectedShape != null)
                {
                    selectedShape.Width = pen.Width;
                    pictureBox1.Invalidate();
                }
            };

            
            pictureBox1.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                
                e.Graphics.DrawImage(bmp, 0, 0);

                
                foreach (var shape in shapes)
                {
                    using (Pen p = new Pen(shape.Color, shape.Width))
                    {
                        if (shape.Type == "Rectangle")
                            e.Graphics.DrawRectangle(p, shape.Bounds);
                        else if (shape.Type == "Ellipse")
                            e.Graphics.DrawEllipse(p, shape.Bounds);
                    }
                }

                
                if (selectedShape != null)
                {
                    using (Pen dashPen = new Pen(Color.DodgerBlue, 1) { DashStyle = DashStyle.Dash })
                    {
                        e.Graphics.DrawRectangle(dashPen, selectedShape.Bounds);
                    }

                    foreach (Rectangle handle in GetHandles(selectedShape.Bounds))
                    {
                        e.Graphics.FillRectangle(Brushes.White, handle);
                        e.Graphics.DrawRectangle(Pens.Black, handle);
                    }
                }
            };

            
            pictureBox1.MouseDown += (s, e) =>
            {
                if (e.Button != MouseButtons.Left) return;

                startPoint = e.Location;
                lastMousePos = e.Location;

               
                if (selectedShape != null)
                {
                    int h = HitTestHandles(selectedShape.Bounds, e.Location);
                    if (h != -1)
                    {
                        activeHandle = h;
                        return;
                    }
                }

                
                if (currentTool == "Rectangle" || currentTool == "Ellipse" || currentTool == "Select")
                {
                    
                    for (int i = shapes.Count - 1; i >= 0; i--)
                    {
                       
                        Rectangle hitArea = Rectangle.Inflate(shapes[i].Bounds, 6, 6);
                        if (hitArea.Contains(e.Location))
                        {
                            selectedShape = shapes[i];
                            activeHandle = 0; 
                            pictureBox1.Invalidate();
                            return;
                        }
                    }

                    
                    selectedShape = null;
                    pictureBox1.Invalidate();

                    
                    if (currentTool == "Rectangle" || currentTool == "Ellipse")
                    {
                        isDrawing = true;
                        selectedShape = new Shape
                        {
                            Type = currentTool,
                            Bounds = new Rectangle(e.X, e.Y, 0, 0),
                            Color = pen.Color,
                            Width = pen.Width
                        };
                        shapes.Add(selectedShape);
                    }
                }
            };

            pictureBox1.MouseMove += (s, e) =>
            {
               
                UpdateCursor(e.Location);

                if (e.Button != MouseButtons.Left) return;

                if (currentTool == "Pen")
                {
                    g.DrawLine(pen, lastMousePos, e.Location);
                    lastMousePos = e.Location;
                    pictureBox1.Invalidate();
                }
                else if (currentTool == "Eraser")
                {
                    g.DrawLine(eraserPen, lastMousePos, e.Location);
                    lastMousePos = e.Location;
                    pictureBox1.Invalidate();
                }
                else if (isDrawing && selectedShape != null)
                {
                    
                    int x = Math.Min(startPoint.X, e.X);
                    int y = Math.Min(startPoint.Y, e.Y);
                    int w = Math.Abs(startPoint.X - e.X);
                    int h = Math.Abs(startPoint.Y - e.Y);
                    selectedShape.Bounds = new Rectangle(x, y, w, h);
                    pictureBox1.Invalidate();
                }
                else if (selectedShape != null && activeHandle != -1)
                {
                    
                    int dx = e.X - lastMousePos.X;
                    int dy = e.Y - lastMousePos.Y;
                    Rectangle b = selectedShape.Bounds;

                    if (activeHandle == 0) 
                    {
                        b.X += dx;
                        b.Y += dy;
                    }
                    else
                    {
                       
                        if (activeHandle == 1 || activeHandle == 7 || activeHandle == 8) { b.X += dx; b.Width -= dx; }
                        if (activeHandle == 1 || activeHandle == 2 || activeHandle == 3) { b.Y += dy; b.Height -= dy; }
                        if (activeHandle == 3 || activeHandle == 4 || activeHandle == 5) { b.Width += dx; }
                        if (activeHandle == 5 || activeHandle == 6 || activeHandle == 7) { b.Height += dy; }
                    }

                    selectedShape.Bounds = b;
                    lastMousePos = e.Location;
                    pictureBox1.Invalidate();
                }
            };

            
            pictureBox1.MouseUp += (s, e) =>
            {
                if (isDrawing && selectedShape != null)
                {
                    
                    if (selectedShape.Bounds.Width < 3 && selectedShape.Bounds.Height < 3)
                    {
                        shapes.Remove(selectedShape);
                        selectedShape = null;
                    }
                }

                
                if (selectedShape != null)
                {
                    selectedShape.Bounds = NormalizeRect(selectedShape.Bounds);
                }

                isDrawing = false;
                activeHandle = -1;
                pictureBox1.Invalidate();
            };
        }

        
        private Rectangle[] GetHandles(Rectangle r)
        {
            int s = 8; 
            int hs = s / 2;
            return new Rectangle[]
            {
                new Rectangle(r.Left - hs, r.Top - hs, s, s),                   
                new Rectangle(r.Left + r.Width / 2 - hs, r.Top - hs, s, s),      
                new Rectangle(r.Right - hs, r.Top - hs, s, s),                   
                new Rectangle(r.Right - hs, r.Top + r.Height / 2 - hs, s, s),    
                new Rectangle(r.Right - hs, r.Bottom - hs, s, s),                
                new Rectangle(r.Left + r.Width / 2 - hs, r.Bottom - hs, s, s),   
                new Rectangle(r.Left - hs, r.Bottom - hs, s, s),                
                new Rectangle(r.Left - hs, r.Top + r.Height / 2 - hs, s, s)      
            };
        }

        
        private int HitTestHandles(Rectangle r, Point p)
        {
            Rectangle[] handles = GetHandles(r);
            for (int i = 0; i < handles.Length; i++)
            {
                if (Rectangle.Inflate(handles[i], 3, 3).Contains(p))
                    return i + 1;
            }
            return -1;
        }

       
        private void UpdateCursor(Point p)
        {
            if (selectedShape == null)
            {
                pictureBox1.Cursor = Cursors.Default;
                return;
            }

            int h = HitTestHandles(selectedShape.Bounds, p);
            switch (h)
            {
                case 1: case 5: pictureBox1.Cursor = Cursors.SizeNWSE; break;
                case 3: case 7: pictureBox1.Cursor = Cursors.SizeNESW; break;
                case 2: case 6: pictureBox1.Cursor = Cursors.SizeNS; break;
                case 4: case 8: pictureBox1.Cursor = Cursors.SizeWE; break;
                default:
                    if (selectedShape.Bounds.Contains(p))
                        pictureBox1.Cursor = Cursors.SizeAll;
                    else
                        pictureBox1.Cursor = Cursors.Default;
                    break;
            }
        }

        
        private Rectangle NormalizeRect(Rectangle r)
        {
            int x = r.Width < 0 ? r.X + r.Width : r.X;
            int y = r.Height < 0 ? r.Y + r.Height : r.Y;
            int w = Math.Abs(r.Width);
            int h = Math.Abs(r.Height);
            return new Rectangle(x, y, w, h);
        }

        private void Form1_Load(object sender, EventArgs e)
        {
        }

        
        private void button1_Click(object sender, EventArgs e)
        {
            SaveFileDialog sv = new SaveFileDialog();
            sv.Filter = "PNG Image|*.png|JPEG Image|*.jpg";
            if (sv.ShowDialog() == DialogResult.OK)
            {
                using (Bitmap finalBmp = new Bitmap(bmp))
                using (Graphics finalG = Graphics.FromImage(finalBmp))
                {
                    finalG.SmoothingMode = SmoothingMode.AntiAlias;
                    foreach (var shape in shapes)
                    {
                        using (Pen p = new Pen(shape.Color, shape.Width))
                        {
                            if (shape.Type == "Rectangle")
                                finalG.DrawRectangle(p, shape.Bounds);
                            else if (shape.Type == "Ellipse")
                                finalG.DrawEllipse(p, shape.Bounds);
                        }
                    }

                    ImageFormat format = sv.FilterIndex == 2 ? ImageFormat.Jpeg : ImageFormat.Png;
                    finalBmp.Save(sv.FileName, format);
                }
                MessageBox.Show("Image saved successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }
    }
}