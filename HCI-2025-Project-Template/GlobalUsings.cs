// Global using directives za cijeli projekat
// Rješava ambiguity između WPF i Windows Forms

global using System;
global using System.Collections.Generic;
global using System.Linq;
global using System.Text;
global using System.Threading.Tasks;

// WPF specifični namespace-ovi - koristimo WPF Application, ne Windows Forms
global using Application = System.Windows.Application;
global using MessageBox = System.Windows.MessageBox;
