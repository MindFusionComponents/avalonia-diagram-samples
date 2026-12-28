//
// Copyright (c) 2026, MindFusion LLC - Bulgaria.
//

using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;

namespace MindFusion.Diagramming.Avalonia.Samples.CS.Demo
{
	public partial class App : Application
	{
		public override void Initialize()
		{
			AvaloniaXamlLoader.Load(this);
		}

		public override void OnFrameworkInitializationCompleted()
		{
			if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
				desktop.MainWindow = new MainWindow();

			base.OnFrameworkInitializationCompleted();
		}
	}
}
