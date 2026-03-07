using System;
using System.Collections.Generic;
using System.Windows.Media;

namespace HCI_2025_Project_Template.Themes
{
    public class ThemeColor
    {
        public string Name { get; set; }
        public Color Color { get; set; }
        public ThemeColor(string name, Color color) 
        {
            Name = name;
            Color = color;
        }
    }
}
