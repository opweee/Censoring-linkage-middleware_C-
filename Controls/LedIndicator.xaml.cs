using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using MarkingBridge.Models;

namespace MarkingBridge.Controls
{
    public partial class LedIndicator : UserControl
    {
        public static readonly DependencyProperty StateProperty =
            DependencyProperty.Register(nameof(State), typeof(string), typeof(LedIndicator),
                new PropertyMetadata(SignalConstants.NONE, OnStateChanged));

        public string State
        {
            get => (string)GetValue(StateProperty);
            set => SetValue(StateProperty, value);
        }

        private static void OnStateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is LedIndicator indicator)
                indicator.UpdateVisual();
        }

        public LedIndicator()
        {
            InitializeComponent();
            UpdateVisual();
        }

        public void SetState(string state)
        {
            State = state;
        }

        private void UpdateVisual()
        {
            Brush fill, stroke;

            switch (State)
            {
                case SignalConstants.OK:
                case SignalConstants.TRUE:
                    fill = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#10b981"));
                    stroke = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#059669"));
                    break;
                case SignalConstants.NG:
                    fill = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#ef4444"));
                    stroke = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#dc2626"));
                    break;
                case SignalConstants.START:
                    fill = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#3b82f6"));
                    stroke = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#2563eb"));
                    break;
                default:
                    fill = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#e5e7eb"));
                    stroke = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#d0d5dd"));
                    break;
            }

            InnerEllipse.Fill = fill;
            OuterEllipse.Stroke = stroke;
        }
    }
}
