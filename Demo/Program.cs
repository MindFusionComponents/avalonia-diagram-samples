//
// Copyright (c) 2026, MindFusion LLC - Bulgaria.
//

using System;
using Avalonia;

namespace MindFusion.Diagramming.Avalonia.Samples.CS.Demo
{
	internal sealed class Program
	{
		[STAThread]
		public static void Main(string[] args)
		{
			BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
		}

		public static AppBuilder BuildAvaloniaApp()
		{
			return AppBuilder.Configure<App>()
				.UsePlatformDetect()
				.WithDeveloperTools()
				.UseMindFusionDiagramming()
				.WithInterFont()
				.LogToTrace();
		}
	}
}
