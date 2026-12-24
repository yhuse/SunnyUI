/******************************************************************************
 * SunnyUI 开源控件库、工具类库、扩展类库、多页面开发框架。
 * CopyRight (C) 2012-2026 ShenYongHua(沈永华).
 * QQ群：56829229 QQ：17612584 EMail：SunnyUI@QQ.Com
 *
 * Blog:   https://www.cnblogs.com/yhuse
 * Gitee:  https://gitee.com/yhuse/SunnyUI
 * GitHub: https://github.com/yhuse/SunnyUI
 *
 * SunnyUI.dll can be used for free under the GPL-3.0 license.
 * If you use this code, please keep this note.
 * 如果您使用此代码，请保留此说明。
 ******************************************************************************
 * 文件名称: UGraphics.cs
 * 文件说明: GDI扩展类
 * 当前版本: V3.1
 * 创建日期: 2020-08-20
 *
 * 2021-08-20: V3.0.6 整理了一些GDI绘图的常用方法扩展
 * 2023-03-28: V3.3.4 重构了一遍绘图方法
 * 2026-05-14: V3.9.6 缓存了常用的Pen和Brush对象，避免重复创建
 * 2026-11-30: V3.9.9 缓存改为线程级，修复等待窗等多线程绘制时的GDI+对象冲突
******************************************************************************/

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Sunny.UI
{
    /// <summary>
    /// GDI扩展类
    /// </summary>
    public static class GraphicsEx
    {
        public static SolidBrush SetColor(this SolidBrush brush, Color color)
        {
            if (brush == null) return new SolidBrush(color);

            brush.Color = color;
            return brush;
        }

        public static Pen SetColor(this Pen pen, Color color)
        {
            if (pen == null) return new Pen(color);

            pen.Color = color;
            return pen;
        }

        // GDI+ 的 Pen/Brush 不是线程安全的，缓存必须线程私有。等待窗等窗体在独立线程上绘制，
        // 进程级缓存会让两个线程同时使用同一个 GDI+ 对象，抛出“对象当前正在其他地方使用”。
        [ThreadStatic] private static Dictionary<Color, Pen> _pens;
        [ThreadStatic] private static Dictionary<Color, Brush> _brushes;

        public static Pen GetPen(Color color)
        {
            Dictionary<Color, Pen> pens = _pens ??= new Dictionary<Color, Pen>();
            if (!pens.TryGetValue(color, out Pen pen))
            {
                pen = new Pen(color);
                pens[color] = pen;
            }

            return pen;
        }

        public static Brush GetBrush(Color color)
        {
            Dictionary<Color, Brush> brushes = _brushes ??= new Dictionary<Color, Brush>();
            if (!brushes.TryGetValue(color, out Brush brush))
            {
                brush = new SolidBrush(color);
                brushes[color] = brush;
            }

            return brush;
        }

        public static string TruncateText(Graphics graphics, string text, Font font, float maxWidth)
        {
            // If the text is empty or null, return it as-is.
            if (string.IsNullOrEmpty(text)) return text;

            // Measure the original string.
            SizeF size = graphics.MeasureString(text, font);

            // If the original string fits within the width, return it as-is.
            if (size.Width <= maxWidth) return text;

            // Otherwise, truncate the string until it fits.
            string truncatedText = text;
            for (int i = text.Length; i > 0; i--)
            {
                truncatedText = text.Left(i) + "...";
                size = graphics.MeasureString(truncatedText, font);
                if (size.Width <= maxWidth)
                    break;
            }

            return truncatedText;
        }

        public static void DrawTruncateString(this Graphics g, string text, Font font, Color color, Rectangle rect, float maxWidth, HorizontalAlignment alignment)
        {
            text = TruncateText(g, text, font, maxWidth);
            g.DrawString(text, font, color, rect, alignment.ToContentAlignment());
        }

        internal static ContentAlignment ToContentAlignment(this HorizontalAlignment alignment)
        {
            switch (alignment)
            {
                case HorizontalAlignment.Left: return ContentAlignment.MiddleLeft;
                case HorizontalAlignment.Center: return ContentAlignment.MiddleCenter;
                case HorizontalAlignment.Right: return ContentAlignment.MiddleRight;
            }

            return ContentAlignment.MiddleLeft;
        }

        internal static HorizontalAlignment ToHorizontalAlignment(this ContentAlignment alignment)
        {
            switch (alignment)
            {
                case ContentAlignment.TopLeft:
                case ContentAlignment.MiddleLeft:
                case ContentAlignment.BottomLeft:
                    return HorizontalAlignment.Left;
                case ContentAlignment.TopCenter:
                case ContentAlignment.MiddleCenter:
                case ContentAlignment.BottomCenter:
                    return HorizontalAlignment.Center;
                case ContentAlignment.TopRight:
                case ContentAlignment.MiddleRight:
                case ContentAlignment.BottomRight:
                    return HorizontalAlignment.Right;
            }

            return HorizontalAlignment.Left;
        }


        public static void DrawString(this Graphics g, string text, Font font, Color color, Rectangle rect, ContentAlignment alignment, int offsetX = 0, int offsetY = 0)
        {
            if (text.IsNullOrEmpty()) return;
            rect.Offset(offsetX, offsetY);
            Size size = TextRenderer.MeasureText(text, font);
            int left = 0, top = 0;

            switch (alignment)
            {
                case ContentAlignment.TopLeft:
                case ContentAlignment.MiddleLeft:
                case ContentAlignment.BottomLeft:
                    left = rect.Left + 1;
                    break;
                case ContentAlignment.TopCenter:
                case ContentAlignment.MiddleCenter:
                case ContentAlignment.BottomCenter:
                    left = rect.Left + (rect.Width - size.Width) / 2;
                    break;
                case ContentAlignment.TopRight:
                case ContentAlignment.MiddleRight:
                case ContentAlignment.BottomRight:
                    left = rect.Left + rect.Width - size.Width - 1;
                    break;
            }

            switch (alignment)
            {
                case ContentAlignment.TopLeft:
                case ContentAlignment.TopCenter:
                case ContentAlignment.TopRight:
                    top = rect.Top + 1;
                    break;
                case ContentAlignment.MiddleLeft:
                case ContentAlignment.MiddleCenter:
                case ContentAlignment.MiddleRight:

                    top = rect.Top + (rect.Height - size.Height) / 2;
                    break;
                case ContentAlignment.BottomCenter:
                case ContentAlignment.BottomLeft:
                case ContentAlignment.BottomRight:
                    top = rect.Top + rect.Height - size.Height - 1;
                    break;
            }

            TextRenderer.DrawText(g, text, font, new Point(left, top), color);
        }

        public static void DrawString(this Graphics g, string text, Font font, Color color, Color backColor, Rectangle rect, ContentAlignment alignment, int offsetX = 0, int offsetY = 0)
        {
            if (text.IsNullOrEmpty()) return;
            rect.Offset(offsetX, offsetY);
            Size size = TextRenderer.MeasureText(text, font);
            int left = 0, top = 0;

            switch (alignment)
            {
                case ContentAlignment.TopLeft:
                case ContentAlignment.MiddleLeft:
                case ContentAlignment.BottomLeft:
                    left = rect.Left + 1;
                    break;
                case ContentAlignment.TopCenter:
                case ContentAlignment.MiddleCenter:
                case ContentAlignment.BottomCenter:
                    left = rect.Left + (rect.Width - size.Width) / 2;
                    break;
                case ContentAlignment.TopRight:
                case ContentAlignment.MiddleRight:
                case ContentAlignment.BottomRight:
                    left = rect.Left + rect.Width - size.Width - 1;
                    break;
            }

            switch (alignment)
            {
                case ContentAlignment.TopLeft:
                case ContentAlignment.TopCenter:
                case ContentAlignment.TopRight:
                    top = rect.Top + 1;
                    break;
                case ContentAlignment.MiddleLeft:
                case ContentAlignment.MiddleCenter:
                case ContentAlignment.MiddleRight:

                    top = rect.Top + (rect.Height - size.Height) / 2;
                    break;
                case ContentAlignment.BottomCenter:
                case ContentAlignment.BottomLeft:
                case ContentAlignment.BottomRight:
                    top = rect.Top + rect.Height - size.Height - 1;
                    break;
            }

            TextRenderer.DrawText(g, text, font, new Point(left, top), color, backColor);
        }

        public static void DrawString(this Graphics g, string text, Font font, Color color, Rectangle rect, StringAlignment alignment, StringAlignment lineAlignment, int offsetX = 0, int offsetY = 0)
        {
            if (text.IsNullOrEmpty()) return;
            rect.Offset(offsetX, offsetY);
            Size size = TextRenderer.MeasureText(text, font);
            int left = 0, top = 0;

            switch (alignment)
            {
                case StringAlignment.Near:
                    left = rect.Left + 1;
                    break;
                case StringAlignment.Center:
                    left = rect.Left + (rect.Width - size.Width) / 2;
                    break;
                case StringAlignment.Far:
                    left = rect.Left + rect.Width - size.Width - 1;
                    break;
            }

            switch (lineAlignment)
            {
                case StringAlignment.Near:
                    top = rect.Top + 1;
                    break;
                case StringAlignment.Center:
                    top = rect.Top + (rect.Height - size.Height) / 2;
                    break;
                case StringAlignment.Far:
                    top = rect.Top + rect.Height - size.Height - 1;
                    break;
            }

            TextRenderer.DrawText(g, text, font, new Point(left, top), color);
        }

        public static void DrawString(this Graphics g, string text, Font font, Color color, Color backColor, Rectangle rect, StringAlignment alignment, StringAlignment lineAlignment, int offsetX = 0, int offsetY = 0)
        {
            if (text.IsNullOrEmpty()) return;
            rect.Offset(offsetX, offsetY);
            Size size = TextRenderer.MeasureText(text, font);
            int left = 0, top = 0;

            switch (alignment)
            {
                case StringAlignment.Near:
                    left = rect.Left + 1;
                    break;
                case StringAlignment.Center:
                    left = rect.Left + (rect.Width - size.Width) / 2;
                    break;
                case StringAlignment.Far:
                    left = rect.Left + rect.Width - size.Width - 1;
                    break;
            }

            switch (lineAlignment)
            {
                case StringAlignment.Near:
                    top = rect.Top + 1;
                    break;
                case StringAlignment.Center:
                    top = rect.Top + (rect.Height - size.Height) / 2;
                    break;
                case StringAlignment.Far:
                    top = rect.Top + rect.Height - size.Height - 1;
                    break;
            }

            TextRenderer.DrawText(g, text, font, new Point(left, top), color, backColor);
        }

        public static void DrawString(this Graphics g, string text, Font font, Color color, Rectangle rect, HorizontalAlignment horizontalAlignment, int offsetX = 0, int offsetY = 0)
        {
            StringAlignment alignment = StringAlignment.Center;
            if (horizontalAlignment == HorizontalAlignment.Left) alignment = StringAlignment.Near;
            if (horizontalAlignment == HorizontalAlignment.Right) alignment = StringAlignment.Far;
            g.DrawString(text, font, color, rect, alignment, StringAlignment.Center, offsetX, offsetY);
        }

        public static void DrawString(this Graphics g, string text, Font font, Color color, Color backColor, Rectangle rect, HorizontalAlignment horizontalAlignment, int offsetX = 0, int offsetY = 0)
        {
            StringAlignment alignment = StringAlignment.Center;
            if (horizontalAlignment == HorizontalAlignment.Left) alignment = StringAlignment.Near;
            if (horizontalAlignment == HorizontalAlignment.Right) alignment = StringAlignment.Far;
            g.DrawString(text, font, color, backColor, rect, alignment, StringAlignment.Center, offsetX, offsetY);
        }

        /// <summary>
        /// 绘制字符串
        /// </summary>
        /// <param name="g">绘图图元</param>
        /// <param name="text">文字</param>
        /// <param name="font">字体</param>
        /// <param name="color">颜色</param>
        /// <param name="x">水平位置</param>
        /// <param name="y">垂直位置</param>
        public static void DrawString(this Graphics g, string text, Font font, Color color, float x, float y)
        {
            if (text.IsNullOrEmpty()) return;
            g.DrawString(text, font, GetBrush(color), x, y);
        }

        /// <summary>
        /// 绘制字符串
        /// </summary>
        /// <param name="g">绘图图元</param>
        /// <param name="text">文字</param>
        /// <param name="font">字体</param>
        /// <param name="color">颜色</param>
        /// <param name="borderColor">描边颜色</param>
        /// <param name="x">水平位置</param>
        /// <param name="y">垂直位置</param>
        public static void DrawString(this Graphics g, string text, Font font, Color color, Color borderColor, float x, float y)
        {
            g.DrawString(text, font, borderColor, x - 1, y - 1);
            g.DrawString(text, font, borderColor, x - 1, y);
            g.DrawString(text, font, borderColor, x - 1, y + 1);
            g.DrawString(text, font, borderColor, x, y - 1);
            g.DrawString(text, font, borderColor, x, y + 1);
            g.DrawString(text, font, borderColor, x + 1, y - 1);
            g.DrawString(text, font, borderColor, x + 1, y);
            g.DrawString(text, font, borderColor, x + 1, y + 1);
            g.DrawString(text, font, color, x, y);
        }

        /// <summary>
        /// 以文字中心点为原点，旋转文字
        /// </summary>
        /// <param name="g">绘图图元</param>
        /// <param name="text">文字</param>
        /// <param name="font">字体</param>
        /// <param name="color">颜色</param>
        /// <param name="centerPoint">文字中心点</param>
        /// <param name="angle">角度</param>
        public static void DrawRotateString(this Graphics g, string text, Font font, Color color, PointF centerPoint, float angle, int offsetX = 0, int offsetY = 0)
        {
            if (text.IsNullOrEmpty()) return;
            g.DrawRotateString(text, font, GetBrush(color), centerPoint, angle, offsetX, offsetY);
        }

        /// <summary>
        /// 以文字中心点为原点，旋转文字
        /// </summary>
        /// <param name="g">绘图图元</param>
        /// <param name="text">文字</param>
        /// <param name="font">字体</param>
        /// <param name="brush">笔刷</param>
        /// <param name="centerPoint">文字中心点</param>
        /// <param name="angle">角度</param>
        private static void DrawRotateString(this Graphics g, string text, Font font, Brush brush, PointF centerPoint, float angle, int offsetX = 0, int offsetY = 0)
        {
            if (text.IsNullOrEmpty()) return;
            SizeF sf = TextRenderer.MeasureText(text, font);
            float x1 = centerPoint.X - sf.Width / 2.0f + offsetX;
            float y1 = centerPoint.Y - sf.Height / 2.0f + offsetY;

            // 把画板的原点(默认是左上角)定位移到文字中心
            g.TranslateTransform(x1 + sf.Width / 2.0f, y1 + sf.Height / 2.0f);
            // 旋转画板
            g.RotateTransform(angle);
            // 回退画板x,y轴移动过的距离
            g.TranslateTransform(-(x1 + sf.Width / 2.0f), -(y1 + sf.Height / 2.0f));
            g.DrawString(text, font, brush, x1, y1);

            //恢复
            g.TranslateTransform(x1 + sf.Width / 2.0f, y1 + sf.Height / 2.0f);
            g.RotateTransform(-angle);
            g.TranslateTransform(-(x1 + sf.Width / 2.0f), -(y1 + sf.Height / 2.0f));
        }

        /// <summary>
        /// 以旋转点为原点，旋转文字
        /// </summary>
        /// <param name="g">绘图图元</param>
        /// <param name="text">文本</param>
        /// <param name="font">字体</param>
        /// <param name="brush">填充</param>
        /// <param name="rotatePoint">旋转点</param>
        /// <param name="format">布局方式</param>
        /// <param name="angle">角度</param>
        private static void DrawRotateString(this Graphics g, string text, Font font, Brush brush, PointF rotatePoint, StringFormat format, float angle)
        {
            if (text.IsNullOrEmpty()) return;
            // Save the matrix
            Matrix mtxSave = g.Transform;
            Matrix mtxRotate = g.Transform;
            mtxRotate.RotateAt(angle, rotatePoint);
            g.Transform = mtxRotate;
            g.DrawString(text, font, brush, rotatePoint, format);

            // Reset the matrix
            g.Transform = mtxSave;
        }

        /// <summary>
        /// 绘制字符串
        /// </summary>
        /// <param name="g">绘图图元</param>
        /// <param name="text">文字</param>
        /// <param name="font">字体</param>
        /// <param name="color">颜色</param>
        /// <param name="rotatePoint">旋转点</param>
        /// <param name="format">格式</param>
        /// <param name="angle">角度</param>
        public static void DrawRotateString(this Graphics g, string text, Font font, Color color, PointF rotatePoint, StringFormat format, float angle)
        {
            if (text.IsNullOrEmpty()) return;
            g.DrawRotateString(text, font, GetBrush(color), rotatePoint, format, angle);
        }


        /// <summary>
        /// 绘制直线
        /// </summary>
        /// <param name="g">绘图图元</param>
        /// <param name="color">颜色</param>
        /// <param name="pt1">点1</param>
        /// <param name="pt2">点2</param>
        /// <param name="smooth">平滑</param>
        /// <param name="penWidth">笔宽</param>
        public static void DrawLine(this Graphics g, Color color, Point pt1, Point pt2, bool smooth = false)
        => g.DrawLine(color, pt1.X, pt1.Y, pt2.X, pt2.Y, smooth);

        /// <summary>
        /// 绘制直线
        /// </summary>
        /// <param name="g">绘图图元</param>
        /// <param name="color">颜色</param>
        /// <param name="x1">点1水平位置</param>
        /// <param name="y1">点1垂直位置</param>
        /// <param name="x2">点2水平位置</param>
        /// <param name="y2">点2垂直位置</param>
        /// <param name="smooth">平滑</param>
        /// <param name="penWidth">笔宽</param>
        public static void DrawLine(this Graphics g, Color color, float x1, float y1, float x2, float y2, bool smooth = false)
        {
            if (y1.IsNanOrInfinity() || y2.IsNanOrInfinity() || x1.IsNanOrInfinity() || x2.IsNanOrInfinity()) return;
            g.Smooth(smooth);
            g.DrawLine(GetPen(color), x1, y1, x2, y2);
            g.Smooth(false);
        }

        /// <summary>
        /// 绘制直线
        /// </summary>
        /// <param name="g">绘图图元</param>
        /// <param name="color">颜色</param>
        /// <param name="pt1">点1</param>
        /// <param name="pt2">点2</param>
        /// <param name="smooth">平滑</param>
        /// <param name="penWidth">笔宽</param>
        public static void DrawLine(this Graphics g, Color color, PointF pt1, PointF pt2, bool smooth = false)
        => g.DrawLine(color, pt1.X, pt1.Y, pt2.X, pt2.Y, smooth);





        /// <summary>
        /// 绘制闭合曲线
        /// </summary>
        /// <param name="g">绘图图元</param>
        /// <param name="color">颜色</param>
        /// <param name="points">点列表</param>
        /// <param name="smooth">平滑</param>
        /// <param name="penWidth">笔宽</param>
        public static void DrawClosedCurve(this Graphics g, Color color, Point[] points, bool smooth = true)
        {
            g.Smooth(smooth);
            g.DrawClosedCurve(GetPen(color), points);
            g.Smooth(false);
        }

        /// <summary>
        /// 绘制闭合曲线
        /// </summary>
        /// <param name="g">绘图图元</param>
        /// <param name="color">颜色</param>
        /// <param name="points">点列表</param>
        /// <param name="tension">张力</param>
        /// <param name="fillmode">填充模式</param>
        /// <param name="smooth">平滑</param>
        /// <param name="penWidth">笔宽</param>
        public static void DrawClosedCurve(this Graphics g, Color color, Point[] points, float tension, FillMode fillmode, bool smooth = true)
        {
            g.Smooth(smooth);
            g.DrawClosedCurve(GetPen(color), points, tension, fillmode);
            g.Smooth(false);
        }

        /// <summary>
        /// 填充闭合曲线
        /// </summary>
        /// <param name="g">绘图图元</param>
        /// <param name="color">颜色</param>
        /// <param name="points">点列表</param>
        /// <param name="smooth">平滑</param>
        public static void FillClosedCurve(this Graphics g, Color color, Point[] points, bool smooth = true)
        {
            g.Smooth(smooth);
            g.FillClosedCurve(GetBrush(color), points);
            g.Smooth(false);
        }

        /// <summary>
        /// 填充闭合曲线
        /// </summary>
        /// <param name="g">绘图图元</param>
        /// <param name="color">颜色</param>
        /// <param name="points">点列表</param>
        /// <param name="fillmode">填充模式</param>
        /// <param name="tension">张力</param>
        /// <param name="smooth">平滑</param>
        public static void FillClosedCurve(this Graphics g, Color color, Point[] points, FillMode fillmode, float tension, bool smooth = true)
        {
            g.Smooth(smooth);
            g.FillClosedCurve(GetBrush(color), points, fillmode, tension);
            g.Smooth(false);
        }

        /// <summary>
        /// 填充路径
        /// </summary>
        /// <param name="g">绘图图元</param>
        /// <param name="color">颜色</param>
        /// <param name="path">路径</param>
        /// <param name="smooth">平滑</param>
        public static void FillPath(this Graphics g, Color color, GraphicsPath path, bool smooth = true)
        {
            g.Smooth(smooth);
            g.FillPath(GetBrush(color), path);
            g.Smooth(false);
        }

        /// <summary>
        /// 绘制路径
        /// </summary>
        /// <param name="g">绘图图元</param>
        /// <param name="color">颜色</param>
        /// <param name="path">路径</param>
        /// <param name="smooth">平滑</param>
        /// <param name="penWidth">笔宽</param>
        public static void DrawPath(this Graphics g, Color color, GraphicsPath path, bool smooth = true)
        {
            g.Smooth(smooth);
            g.DrawPath(GetPen(color), path);
            g.Smooth(false);
        }

        /// <summary>
        /// 填充椭圆
        /// </summary>
        /// <param name="g">绘图图元</param>
        /// <param name="color">颜色</param>
        /// <param name="rect">区域</param>
        /// <param name="smooth">平滑</param>
        public static void FillEllipse(this Graphics g, Color color, Rectangle rect, bool smooth = true)
        {
            g.Smooth(smooth);
            g.FillEllipse(GetBrush(color), rect);
            g.Smooth(false);
        }

        /// <summary>
        /// 绘制椭圆
        /// </summary>
        /// <param name="g">绘图图元</param>
        /// <param name="color">颜色</param>
        /// <param name="rect">区域</param>
        /// <param name="smooth">平滑</param>
        /// <param name="penWidth">笔宽</param>
        public static void DrawEllipse(this Graphics g, Color color, Rectangle rect, bool smooth = true)
        {
            g.Smooth(smooth);
            g.DrawEllipse(GetPen(color), rect);
            g.Smooth(false);
        }

        /// <summary>
        /// 填充椭圆
        /// </summary>
        /// <param name="g">绘图图元</param>
        /// <param name="color">颜色</param>
        /// <param name="rect">区域</param>
        /// <param name="smooth">平滑</param>
        public static void FillEllipse(this Graphics g, Color color, RectangleF rect, bool smooth = true)
        {
            g.Smooth(smooth);
            g.FillEllipse(GetBrush(color), rect);
            g.Smooth(false);
        }

        /// <summary>
        /// 绘制椭圆
        /// </summary>
        /// <param name="g">绘图图元</param>
        /// <param name="color">颜色</param>
        /// <param name="rect">区域</param>
        /// <param name="smooth">平滑</param>
        /// <param name="penWidth">笔宽</param>
        public static void DrawEllipse(this Graphics g, Color color, RectangleF rect, bool smooth = true)
        {
            g.Smooth(smooth);
            g.DrawEllipse(GetPen(color), rect);
            g.Smooth(false);
        }

        /// <summary>
        /// 填充椭圆
        /// </summary>
        /// <param name="g">绘图图元</param>
        /// <param name="color">颜色</param>
        /// <param name="left">左边距</param>
        /// <param name="top">顶边距</param>
        /// <param name="width">宽度</param>
        /// <param name="height">高度</param>
        /// <param name="smooth">平滑</param>
        public static void FillEllipse(this Graphics g, Color color, int left, int top, int width, int height, bool smooth = true)
         => g.FillEllipse(color, new Rectangle(left, top, width, height), smooth);

        /// <summary>
        /// 绘制椭圆
        /// </summary>
        /// <param name="g">绘图图元</param>
        /// <param name="color">颜色</param>
        /// <param name="left">左边距</param>
        /// <param name="top">顶边距</param>
        /// <param name="width">宽度</param>
        /// <param name="height">高度</param>
        /// <param name="smooth">平滑</param>
        /// <param name="penWidth">笔宽</param>
        public static void DrawEllipse(this Graphics g, Color color, int left, int top, int width, int height, bool smooth = true)
         => g.DrawEllipse(color, new Rectangle(left, top, width, height), smooth);

        /// <summary>
        /// 填充椭圆
        /// </summary>
        /// <param name="g">绘图图元</param>
        /// <param name="color">颜色</param>
        /// <param name="left">左边距</param>
        /// <param name="top">顶边距</param>
        /// <param name="width">宽度</param>
        /// <param name="height">高度</param>
        /// <param name="smooth">平滑</param>
        public static void FillEllipse(this Graphics g, Color color, float left, float top, float width, float height, bool smooth = true)
         => g.FillEllipse(color, new RectangleF(left, top, width, height), smooth);

        /// <summary>
        /// 绘制椭圆
        /// </summary>
        /// <param name="g">绘图图元</param>
        /// <param name="color">颜色</param>
        /// <param name="left">左边距</param>
        /// <param name="top">顶边距</param>
        /// <param name="width">宽度</param>
        /// <param name="height">高度</param>
        /// <param name="smooth">平滑</param>
        /// <param name="penWidth">笔宽</param>
        public static void DrawEllipse(this Graphics g, Color color, float left, float top, float width, float height, bool smooth = true)
        => g.DrawEllipse(color, new RectangleF(left, top, width, height), smooth);

        /// <summary>
        /// 填充矩形
        /// </summary>
        /// <param name="g">绘图图元</param>
        /// <param name="color">颜色</param>
        /// <param name="rect">区域</param>
        /// <param name="smooth">平滑</param>
        public static void FillRectangle(this Graphics g, Color color, Rectangle rect, bool smooth = false)
        {
            g.Smooth(smooth);
            g.FillRectangle(GetBrush(color), rect);
            g.Smooth(false);
        }

        /// <summary>
        /// 绘制矩形
        /// </summary>
        /// <param name="g">绘图图元</param>
        /// <param name="color">颜色</param>
        /// <param name="rect">区域</param>
        /// <param name="smooth">平滑</param>
        /// <param name="penWidth">笔宽</param>
        public static void DrawRectangle(this Graphics g, Color color, Rectangle rect, bool smooth = false)
        {
            g.Smooth(smooth);
            g.DrawRectangle(GetPen(color), rect);
            g.Smooth(false);
        }

        /// <summary>
        /// 填充矩形
        /// </summary>
        /// <param name="g">绘图图元</param>
        /// <param name="color">颜色</param>
        /// <param name="rect">区域</param>
        /// <param name="smooth">平滑</param>
        public static void FillRectangle(this Graphics g, Color color, RectangleF rect, bool smooth = false)
        {
            g.Smooth(smooth);
            g.FillRectangle(GetBrush(color), rect);
            g.Smooth(false);
        }

        /// <summary>
        /// 绘制矩形
        /// </summary>
        /// <param name="g">绘图图元</param>
        /// <param name="color">颜色</param>
        /// <param name="rect">区域</param>
        /// <param name="smooth">平滑</param>
        /// <param name="penWidth">笔宽</param>
        public static void DrawRectangle(this Graphics g, Color color, RectangleF rect, bool smooth = false)
        {
            g.Smooth(smooth);
            g.DrawRectangle(GetPen(color), rect.X, rect.Y, rect.Width, rect.Height);
            g.Smooth(false);
        }

        /// <summary>
        /// 填充矩形
        /// </summary>
        /// <param name="g">绘图图元</param>
        /// <param name="color">颜色</param>
        /// <param name="left">左边距</param>
        /// <param name="top">顶边距</param>
        /// <param name="width">宽度</param>
        /// <param name="height">高度</param>
        /// <param name="smooth">平滑</param>
        public static void FillRectangle(this Graphics g, Color color, int left, int top, int width, int height, bool smooth = false)
        => g.FillRectangle(color, new Rectangle(left, top, width, height), smooth);

        /// <summary>
        /// 绘制矩形
        /// </summary>
        /// <param name="g">绘图图元</param>
        /// <param name="color">颜色</param>
        /// <param name="left">左边距</param>
        /// <param name="top">顶边距</param>
        /// <param name="width">宽度</param>
        /// <param name="height">高度</param>
        /// <param name="smooth">平滑</param>
        /// <param name="penWidth">笔宽</param>
        public static void DrawRectangle(this Graphics g, Color color, int left, int top, int width, int height, bool smooth = false)
        => g.DrawRectangle(color, new Rectangle(left, top, width, height), smooth);

        /// <summary>
        /// 填充矩形
        /// </summary>
        /// <param name="g">绘图图元</param>
        /// <param name="color">颜色</param>
        /// <param name="left">左边距</param>
        /// <param name="top">顶边距</param>
        /// <param name="width">宽度</param>
        /// <param name="height">高度</param>
        /// <param name="smooth">平滑</param>
        public static void FillRectangle(this Graphics g, Color color, float left, float top, float width, float height, bool smooth = false)
        => g.FillRectangle(color, new RectangleF(left, top, width, height), smooth);

        /// <summary>
        /// 绘制矩形
        /// </summary>
        /// <param name="g">绘图图元</param>
        /// <param name="color">颜色</param>
        /// <param name="left">左边距</param>
        /// <param name="top">顶边距</param>
        /// <param name="width">宽度</param>
        /// <param name="height">高度</param>
        /// <param name="smooth">平滑</param>
        /// <param name="penWidth">笔宽</param>
        public static void DrawRectangle(this Graphics g, Color color, float left, float top, float width, float height, bool smooth = false)
        => g.DrawRectangle(color, new RectangleF(left, top, width, height), smooth);

        /// <summary>
        /// 填充矩形
        /// </summary>
        /// <param name="g">绘图图元</param>
        /// <param name="color">颜色</param>
        /// <param name="rects">多个矩形</param>
        /// <param name="smooth">平滑</param>
        public static void FillRectangles(this Graphics g, Color color, Rectangle[] rects, bool smooth = false)
        {
            g.Smooth(smooth);
            g.FillRectangles(GetBrush(color), rects);
            g.Smooth(false);
        }

        /// <summary>
        /// 填充多个矩形
        /// </summary>
        /// <param name="g">绘图图元</param>
        /// <param name="color">颜色</param>
        /// <param name="rects">多个矩形</param>
        /// <param name="smooth">平滑</param>
        public static void FillRectangles(this Graphics g, Color color, RectangleF[] rects, bool smooth = false)
        {
            g.Smooth(smooth);
            g.FillRectangles(GetBrush(color), rects);
            g.Smooth(false);
        }

        /// <summary>
        /// 绘制图形形状
        /// </summary>
        /// <param name="g">绘图图元</param>
        /// <param name="color">颜色</param>
        /// <param name="region">图形形状</param>
        /// <param name="smooth">平滑</param>
        public static void FillRegion(this Graphics g, Color color, Region region, bool smooth = false)
        {
            g.Smooth(smooth);
            g.FillRegion(GetBrush(color), region);
            g.Smooth(false);
        }

        /// <summary>
        /// 绘制多个矩形
        /// </summary>
        /// <param name="g">绘图图元</param>
        /// <param name="color">颜色</param>
        /// <param name="rects">多个矩形</param>
        /// <param name="smooth">平滑</param>
        /// <param name="penWidth">笔宽</param>
        public static void DrawRectangles(this Graphics g, Color color, Rectangle[] rects, bool smooth = false)
        {
            g.Smooth(smooth);
            g.DrawRectangles(GetPen(color), rects);
            g.Smooth(false);
        }

        /// <summary>
        /// 绘制多个矩形
        /// </summary>
        /// <param name="g">绘图图元</param>
        /// <param name="color">颜色</param>
        /// <param name="rects">多个矩形</param>
        /// <param name="smooth">平滑</param>
        /// <param name="penWidth">笔宽</param>
        public static void DrawRectangles(this Graphics g, Color color, RectangleF[] rects, bool smooth = false)
        {
            g.Smooth(smooth);
            g.DrawRectangles(GetPen(color), rects);
            g.Smooth(false);
        }

        /// <summary>
        /// 绘制圆角矩形
        /// </summary>
        /// <param name="g">绘图图元</param>
        /// <param name="pen">画笔</param>
        /// <param name="rect">区域</param>
        /// <param name="cornerRadius">圆角大小</param>
        /// <param name="smooth">平滑</param>
        public static void DrawRoundRectangle(this Graphics g, Pen pen, Rectangle rect, int cornerRadius, bool smooth = true)
        {
            g.Smooth(smooth);
            if (!UIStyles.GlobalRectangle && cornerRadius > 0)
            {
                using GraphicsPath path = rect.CreateRoundedRectanglePath(cornerRadius);
                g.DrawPath(pen, path);
            }
            else
            {
                g.DrawRectangle(pen, rect);
            }

            g.Smooth(false);
        }

        /// <summary>
        /// 填充圆角矩形
        /// </summary>
        /// <param name="g">绘图图元</param>
        /// <param name="brush">画刷</param>
        /// <param name="rect">区域</param>
        /// <param name="cornerRadius">圆角大小</param>
        public static void FillRoundRectangle(this Graphics g, Brush brush, Rectangle rect, int cornerRadius)
        {
            if (!UIStyles.GlobalRectangle && cornerRadius > 0)
            {
                using GraphicsPath path = rect.CreateRoundedRectanglePath(cornerRadius);
                g.FillPath(brush, path);
            }
            else
            {
                g.FillRectangle(brush, rect);
            }
        }

        /// <summary>
        /// 绘制圆角矩形
        /// </summary>
        /// <param name="g">绘图图元</param>
        /// <param name="pen">画笔</param>
        /// <param name="left">左边距</param>
        /// <param name="top">顶边距</param>
        /// <param name="width">宽度</param>
        /// <param name="height">高度</param>
        /// <param name="cornerRadius">圆角大小</param>
        /// <param name="smooth">平滑</param>
        public static void DrawRoundRectangle(this Graphics g, Pen pen, int left, int top, int width, int height, int cornerRadius, bool smooth = true)
        {
            g.DrawRoundRectangle(pen, new Rectangle(left, top, width, height), cornerRadius, smooth);
        }

        /// <summary>
        /// 填充圆角矩形
        /// </summary>
        /// <param name="g">绘图图元</param>
        /// <param name="brush">画刷</param>
        /// <param name="left">左边距</param>
        /// <param name="top">顶边距</param>
        /// <param name="width">宽度</param>
        /// <param name="height">高度</param>
        /// <param name="cornerRadius">圆角大小</param>
        public static void FillRoundRectangle(this Graphics g, Brush brush, int left, int top, int width, int height, int cornerRadius)
        {
            g.FillRoundRectangle(brush, new Rectangle(left, top, width, height), cornerRadius);
        }

        /// <summary>
        /// 绘制十字线
        /// </summary>
        /// <param name="g">绘图图元</param>
        /// <param name="color">颜色</param>
        /// <param name="center">中心点</param>
        /// <param name="crossSize">十字线大小</param>
        public static void DrawCross(this Graphics g, Color color, Point center, int crossSize = 3)
        {
            g.DrawLine(color, center.X - crossSize, center.Y, center.X + crossSize, center.Y, false);
            g.DrawLine(color, center.X, center.Y - crossSize, center.X, center.Y + crossSize, false);
        }

        /// <summary>
        /// 绘制扇面区域
        /// </summary>
        /// <param name="g">绘图图元</param>
        /// <param name="pen">画笔</param>
        /// <param name="center">中心点</param>
        /// <param name="d1">距离1</param>
        /// <param name="d2">距离2</param>
        /// <param name="startAngle">起始角度</param>
        /// <param name="sweepAngle">扫过角度</param>
        /// <param name="smooth">平滑</param>
        public static void DrawFan(this Graphics g, Pen pen, Point center, float d1, float d2, float startAngle, float sweepAngle, bool smooth = true)
        {
            if (d1.Equals(0))
            {
                g.DrawPie(pen, center.X - d2, center.Y - d2, d2 * 2, d2 * 2, startAngle, sweepAngle);
            }
            else
            {
                using GraphicsPath path = g.CreateFanPath(center, d1, d2, startAngle, sweepAngle);
                g.DrawPath(pen, path);
            }
        }

        /// <summary>
        /// 绘制扇面区域
        /// </summary>
        /// <param name="g">绘图图元</param>
        /// <param name="pen">画笔</param>
        /// <param name="center">中心点</param>
        /// <param name="d1">距离1</param>
        /// <param name="d2">距离2</param>
        /// <param name="startAngle">起始角度</param>
        /// <param name="sweepAngle">扫过角度</param>
        public static void DrawFan(this Graphics g, Pen pen, PointF center, float d1, float d2, float startAngle, float sweepAngle)
        {
            if (d1.Equals(0))
            {
                g.DrawPie(pen, center.X - d2, center.Y - d2, d2 * 2, d2 * 2, startAngle, sweepAngle);
            }
            else
            {
                using GraphicsPath path = g.CreateFanPath(center, d1, d2, startAngle, sweepAngle);
                g.DrawPath(pen, path);
            }
        }

        /// <summary>
        /// 填充扇面区域
        /// </summary>
        /// <param name="g">绘图图元</param>
        /// <param name="color">颜色</param>
        /// <param name="center">中心点</param>
        /// <param name="d1">距离1</param>
        /// <param name="d2">距离2</param>
        /// <param name="startAngle">起始角度</param>
        /// <param name="sweepAngle">扫过角度</param>
        /// <param name="smooth">平滑</param>
        public static void FillFan(this Graphics g, Color color, Point center, float d1, float d2, float startAngle, float sweepAngle, bool smooth = true)
        {
            if (d1.Equals(0))
            {
                g.FillPie(color, center.X - d2, center.Y - d2, d2 * 2, d2 * 2, startAngle, sweepAngle, smooth);
            }
            else
            {
                using GraphicsPath path = g.CreateFanPath(center, d1, d2, startAngle, sweepAngle);
                g.FillPath(color, path, smooth);
            }
        }

        /// <summary>
        /// 填充扇面区域
        /// </summary>
        /// <param name="g">绘图图元</param>
        /// <param name="brush">笔刷</param>
        /// <param name="center">中心点</param>
        /// <param name="d1">距离1</param>
        /// <param name="d2">距离2</param>
        /// <param name="startAngle">起始角度</param>
        /// <param name="sweepAngle">扫过角度</param>
        public static void FillFan(this Graphics g, SolidBrush brush, Point center, float d1, float d2, float startAngle, float sweepAngle)
        {
            if (d1.Equals(0))
            {
                g.FillPie(brush, center.X - d2, center.Y - d2, d2 * 2, d2 * 2, startAngle, sweepAngle);
            }
            else
            {
                using GraphicsPath path = g.CreateFanPath(center, d1, d2, startAngle, sweepAngle);
                g.FillPath(brush, path);
            }
        }

        /// <summary>
        /// 填充扇面区域
        /// </summary>
        /// <param name="g">绘图图元</param>
        /// <param name="color">颜色</param>
        /// <param name="center">中心点</param>
        /// <param name="d1">距离1</param>
        /// <param name="d2">距离2</param>
        /// <param name="startAngle">起始角度</param>
        /// <param name="sweepAngle">扫过角度</param>
        /// <param name="smooth">平滑</param>
        public static void FillFan(this Graphics g, Color color, PointF center, float d1, float d2, float startAngle, float sweepAngle, bool smooth = true)
        {
            if (d1.Equals(0))
            {
                g.FillPie(color, center.X - d2, center.Y - d2, d2 * 2, d2 * 2, startAngle, sweepAngle, smooth);
            }
            else
            {
                using GraphicsPath path = g.CreateFanPath(center, d1, d2, startAngle, sweepAngle);
                g.FillPath(color, path, smooth);
            }
        }

        /// <summary>
        /// 填充扇面区域
        /// </summary>
        /// <param name="g">绘图图元</param>
        /// <param name="brush">笔刷</param>
        /// <param name="center">中心点</param>
        /// <param name="d1">距离1</param>
        /// <param name="d2">距离2</param>
        /// <param name="startAngle">起始角度</param>
        /// <param name="sweepAngle">扫过角度</param>
        public static void FillFan(this Graphics g, SolidBrush brush, PointF center, float d1, float d2, float startAngle, float sweepAngle)
        {
            if (d1.Equals(0))
            {
                g.FillPie(brush, center.X - d2, center.Y - d2, d2 * 2, d2 * 2, startAngle, sweepAngle);
            }
            else
            {
                using GraphicsPath path = g.CreateFanPath(center, d1, d2, startAngle, sweepAngle);
                g.FillPath(brush, path);
            }
        }

        /// <summary>
        /// 填充扇形区域
        /// </summary>
        /// <param name="g">绘图图元</param>
        /// <param name="color">颜色</param>
        /// <param name="x">水平位置</param>
        /// <param name="y">垂直位置</param>
        /// <param name="width">宽度</param>
        /// <param name="height">高度</param>
        /// <param name="startAngle">起始角度</param>
        /// <param name="sweepAngle">扫过角度</param>
        /// <param name="smooth">平滑</param>
        public static void FillPie(this Graphics g, Color color, int x, int y, int width, int height, float startAngle, float sweepAngle, bool smooth = true)
        {
            g.Smooth(smooth);
            g.FillPie(GetBrush(color), x, y, width, height, startAngle, sweepAngle);
            g.Smooth(false);
        }

        /// <summary>
        /// 填充扇形区域
        /// </summary>
        /// <param name="g">绘图图元</param>
        /// <param name="color">颜色</param>
        /// <param name="rect">区域</param>
        /// <param name="startAngle">起始角度</param>
        /// <param name="sweepAngle">扫过角度</param>
        /// <param name="smooth">平滑</param>
        public static void FillPie(this Graphics g, Color color, Rectangle rect, float startAngle, float sweepAngle, bool smooth = true)
        => g.FillPie(color, rect.Left, rect.Top, rect.Width, rect.Height, startAngle, sweepAngle, smooth);

        /// <summary>
        /// 填充扇形区域
        /// </summary>
        /// <param name="g">绘图图元</param>
        /// <param name="color">颜色</param>
        /// <param name="x">水平位置</param>
        /// <param name="y">垂直位置</param>
        /// <param name="width">宽度</param>
        /// <param name="height">高度</param>
        /// <param name="startAngle">起始角度</param>
        /// <param name="sweepAngle">扫过角度</param>
        /// <param name="smooth">平滑</param>
        public static void FillPie(this Graphics g, Color color, float x, float y, float width, float height, float startAngle, float sweepAngle, bool smooth = true)
        {
            g.Smooth(smooth);
            g.FillPie(GetBrush(color), x, y, width, height, startAngle, sweepAngle);
            g.Smooth(false);
        }

        /// <summary>
        /// 填充扇形区域
        /// </summary>
        /// <param name="g">绘图图元</param>
        /// <param name="color">颜色</param>
        /// <param name="rect">区域</param>
        /// <param name="startAngle">起始角度</param>
        /// <param name="sweepAngle">扫过角度</param>
        /// <param name="smooth">平滑</param>
        public static void FillPie(this Graphics g, Color color, RectangleF rect, float startAngle, float sweepAngle, bool smooth = true)
        => g.FillPie(color, rect.Left, rect.Top, rect.Width, rect.Height, startAngle, sweepAngle, smooth);

        /// <summary>
        /// 绘制点
        /// </summary>
        /// <param name="g">绘图图元</param>
        /// <param name="brush">画刷</param>
        /// <param name="x">水平位置</param>
        /// <param name="y">垂直位置</param>
        /// <param name="size">大小</param>
        public static void DrawPoint(this Graphics g, Brush brush, int x, int y, float size)
        => g.FillEllipse(brush, x - size / 2.0f, y - size / 2.0f, size, size);

        /// <summary>
        /// 绘制点
        /// </summary>
        /// <param name="g">绘图图元</param>
        /// <param name="brush">画刷</param>
        /// <param name="x">水平位置</param>
        /// <param name="y">垂直位置</param>
        /// <param name="size">大小</param>
        public static void DrawPoint(this Graphics g, Brush brush, float x, float y, float size)
        => g.FillEllipse(brush, x - size / 2.0f, y - size / 2.0f, size, size);

        /// <summary>
        /// 绘制点
        /// </summary>
        /// <param name="g">绘图图元</param>
        /// <param name="brush">画刷</param>
        /// <param name="point">点</param>
        /// <param name="size">大小</param>
        public static void DrawPoint(this Graphics g, Brush brush, Point point, float size)
        => g.DrawPoint(brush, point.X, point.Y, size);

        /// <summary>
        /// 绘制点
        /// </summary>
        /// <param name="g">绘图图元</param>
        /// <param name="brush">画刷</param>
        /// <param name="point">点</param>
        /// <param name="size">大小</param>
        public static void DrawPoint(this Graphics g, Brush brush, PointF point, float size)
        => g.DrawPoint(brush, point.X, point.Y, size);

        /// <summary>
        /// 绘制两点连线
        /// </summary>
        /// <param name="g">绘图图元</param>
        /// <param name="pen">画笔</param>
        /// <param name="pf1">点1</param>
        /// <param name="pf2">点2</param>
        /// <param name="rect">区域</param>
        /// <param name="smooth">平滑</param>
        public static void DrawTwoPoints(this Graphics g, Pen pen, PointF pf1, PointF pf2, Rectangle rect, bool smooth = true)
        {
            if (pf1.X.IsNan() || pf1.Y.IsNan() || pf2.X.IsNan() || pf2.Y.IsNan()) return;
            bool haveLargePixel = Math.Abs(pf1.X - pf2.X) >= rect.Width * 100 || Math.Abs(pf1.Y - pf2.Y) >= rect.Height * 100;

            //两点都在区域内
            if (pf1.InRect(rect) && pf2.InRect(rect))
            {
                g.Smooth(smooth);
                g.DrawLine(pen, pf1, pf2);
                g.Smooth(false);
                return;
            }

            //无大坐标像素
            if (!haveLargePixel)
            {
                g.Smooth(smooth);
                g.DrawLine(pen, pf1, pf2);
                g.Smooth(false);
                return;
            }

            //垂直线
            if (pf1.X.Equals(pf2.X))
            {
                if (pf1.X <= rect.Left) return;
                if (pf1.X >= rect.Right) return;
                if (pf1.Y <= rect.Top && pf2.Y <= rect.Top) return;
                if (pf1.Y >= rect.Bottom && pf2.Y >= rect.Bottom) return;

                g.Smooth(smooth);
                float yy1 = Math.Min(pf1.Y, pf2.Y);
                float yy2 = Math.Max(pf1.Y, pf2.Y);
                if (yy1 <= rect.Top)
                {
                    if (yy2 <= rect.Bottom) g.DrawLine(pen, pf1.X, rect.Top, pf1.X, yy2);
                    else g.DrawLine(pen, pf1.X, rect.Top, pf1.X, rect.Bottom);
                }
                else
                {
                    if (yy2 <= rect.Bottom) g.DrawLine(pen, pf1.X, yy1, pf1.X, yy2);
                    else g.DrawLine(pen, pf1.X, yy1, pf1.X, rect.Bottom);
                }

                g.Smooth(false);
                return;
            }

            //水平线
            if (pf1.Y.Equals(pf2.Y))
            {
                if (pf1.Y <= rect.Top) return;
                if (pf1.Y >= rect.Bottom) return;
                if (pf1.X <= rect.Left && pf2.X <= rect.Left) return;
                if (pf1.X >= rect.Right && pf2.X >= rect.Right) return;

                g.Smooth(smooth);
                float xx1 = Math.Min(pf1.X, pf2.X);
                float xx2 = Math.Max(pf1.X, pf2.X);
                if (xx1 <= rect.Left)
                {
                    if (xx2 <= rect.Right) g.DrawLine(pen, rect.Left, pf1.Y, xx2, pf1.Y);
                    else g.DrawLine(pen, rect.Left, pf1.Y, rect.Right, pf1.Y);
                }
                else
                {
                    if (xx2 <= rect.Right) g.DrawLine(pen, xx1, pf1.Y, xx2, pf1.Y);
                    else g.DrawLine(pen, xx1, pf1.Y, rect.Right, pf1.Y);
                }

                g.Smooth(false);
                return;
            }

            //判断两个区域是否相交
            RectangleF rect1 = pf1.CreateRectangleF(pf2);
            if (!rect1.IsOverlap(rect)) return;

            double x1 = pf1.CalcX(pf2, rect.Top);
            double x2 = pf1.CalcX(pf2, rect.Bottom);
            double y1 = pf1.CalcY(pf2, rect.Left);
            double y2 = pf1.CalcY(pf2, rect.Right);

            //判断线段是否和区域有交点
            bool isExist = x1.InRange(rect.Left, rect.Right) || x2.InRange(rect.Left, rect.Right) || y1.InRange(rect.Top, rect.Bottom) || y2.InRange(rect.Top, rect.Bottom);
            if (!isExist) return;

            List<PointF> TwoPoints = new List<PointF>();
            if (!pf1.InRect(rect) && !pf2.InRect(rect))
            {
                if (x1.InRange(rect.Left, rect.Right)) TwoPoints.Add(new PointF((float)x1, rect.Top));
                if (x2.InRange(rect.Left, rect.Right)) TwoPoints.Add(new PointF((float)x2, rect.Bottom));
                if (y1.InRange(rect.Top, rect.Bottom)) TwoPoints.Add(new PointF(rect.Left, (float)y1));
                if (y2.InRange(rect.Top, rect.Bottom)) TwoPoints.Add(new PointF(rect.Right, (float)y2));
            }
            else
            {
                PointF center = pf1.InRect(rect) ? pf1 : pf2;
                PointF border = pf2.InRect(rect) ? pf1 : pf2;
                TwoPoints.Add(center);
                if (border.X >= center.X)
                {
                    if (border.Y >= center.Y)
                    {
                        TwoPoints.Add(x2 <= rect.Right ? new PointF((float)x2, rect.Bottom) : new PointF(rect.Right, (float)y2));
                    }
                    else
                    {
                        TwoPoints.Add(x1 <= rect.Right ? new PointF((float)x1, rect.Top) : new PointF(rect.Right, (float)y2));
                    }
                }
                else
                {
                    if (border.Y >= center.Y)
                    {
                        TwoPoints.Add(x2 >= rect.Left ? new PointF((float)x2, rect.Bottom) : new PointF(rect.Left, (float)y1));
                    }
                    else
                    {
                        TwoPoints.Add(x1 >= rect.Left ? new PointF((float)x1, rect.Bottom) : new PointF(rect.Left, (float)y1));
                    }
                }
            }

            if (TwoPoints.Count == 2)
            {
                g.Smooth(smooth);
                g.DrawLine(pen, TwoPoints[0], TwoPoints[1]);
                g.Smooth(false);
            }
            else
            {
                Console.WriteLine(TwoPoints.Count);
            }

            TwoPoints.Clear();
        }
    }
}
