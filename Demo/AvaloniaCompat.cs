//
// Copyright (c) 2026, MindFusion LLC - Bulgaria.
//

global using BitmapSource = Avalonia.Media.Imaging.Bitmap;
global using DependencyProperty = Avalonia.AvaloniaProperty;
global using DragEventArgs = Avalonia.Input.DragEventArgs;
global using ImageSource = Avalonia.Media.IImage;
global using IValueConverter = Avalonia.Data.Converters.IValueConverter;
global using MouseButtonEventArgs = Avalonia.Input.PointerPressedEventArgs;
global using OpenFileDialog = Microsoft.Win32.OpenFileDialog;
global using Point = Avalonia.Point;
global using RoutedEventArgs = Avalonia.Interactivity.RoutedEventArgs;
global using SaveFileDialog = Microsoft.Win32.SaveFileDialog;

using System;
using System.Windows.Forms;
using Avalonia.Controls;

namespace Avalonia
{
	public enum MessageBoxButton
	{
		OK,
		OKCancel,
		YesNo,
	}

	public enum MessageBoxImage
	{
		None,
		Error,
		Question,
	}

	public enum MessageBoxResult
	{
		OK,
		Cancel,
		Yes,
		No,
	}

	public static class MessageBox
	{
		public static MessageBoxResult Show(string message)
		{
			return Show(message, string.Empty);
		}

		public static MessageBoxResult Show(string message, string caption)
		{
			return Show(message, caption, MessageBoxButton.OK, MessageBoxImage.None);
		}

		public static MessageBoxResult Show(
			string message,
			string caption,
			MessageBoxButton button,
			MessageBoxImage image)
		{
			return Map(System.Windows.Forms.MessageBox.Show(
				message,
				caption,
				Map(button),
				Map(image)));
		}

		public static MessageBoxResult Show(
			Window owner,
			string message,
			string caption)
		{
			return Show(message, caption);
		}

		public static MessageBoxResult Show(
			Window owner,
			string message,
			string caption,
			MessageBoxButton button,
			MessageBoxImage image)
		{
			return Show(message, caption, button, image);
		}

		private static MessageBoxButtons Map(MessageBoxButton button)
		{
			switch (button)
			{
				case MessageBoxButton.OKCancel:
					return MessageBoxButtons.OKCancel;
				case MessageBoxButton.YesNo:
					return MessageBoxButtons.YesNo;
				default:
					return MessageBoxButtons.OK;
			}
		}

		private static MessageBoxIcon Map(MessageBoxImage image)
		{
			switch (image)
			{
				case MessageBoxImage.Error:
					return MessageBoxIcon.Error;
				case MessageBoxImage.Question:
					return MessageBoxIcon.Question;
				default:
					return MessageBoxIcon.None;
			}
		}

		private static MessageBoxResult Map(DialogResult result)
		{
			switch (result)
			{
				case DialogResult.OK:
					return MessageBoxResult.OK;
				case DialogResult.Yes:
					return MessageBoxResult.Yes;
				case DialogResult.No:
					return MessageBoxResult.No;
				default:
					return MessageBoxResult.Cancel;
			}
		}
	}
}

namespace Microsoft.Win32
{
	public sealed class OpenFileDialog
	{
		public string FileName { get; set; } = string.Empty;
		public string Filter { get; set; } = string.Empty;
		public string InitialDirectory { get; set; } = string.Empty;
		public string Title { get; set; } = string.Empty;

		public bool? ShowDialog()
		{
			using (var dialog = new System.Windows.Forms.OpenFileDialog())
			{
				dialog.FileName = FileName;
				dialog.Filter = Filter;
				dialog.InitialDirectory = InitialDirectory;
				dialog.Title = Title;

				bool accepted = dialog.ShowDialog() == DialogResult.OK;
				if (accepted)
					FileName = dialog.FileName;

				return accepted;
			}
		}

		public bool? ShowDialog(Window owner)
		{
			return ShowDialog();
		}
	}

	public sealed class SaveFileDialog
	{
		public string FileName { get; set; } = string.Empty;
		public string Filter { get; set; } = string.Empty;
		public string InitialDirectory { get; set; } = string.Empty;
		public string Title { get; set; } = string.Empty;

		public bool? ShowDialog()
		{
			using (var dialog = new System.Windows.Forms.SaveFileDialog())
			{
				dialog.FileName = FileName;
				dialog.Filter = Filter;
				dialog.InitialDirectory = InitialDirectory;
				dialog.Title = Title;

				bool accepted = dialog.ShowDialog() == DialogResult.OK;
				if (accepted)
					FileName = dialog.FileName;

				return accepted;
			}
		}

		public bool? ShowDialog(Window owner)
		{
			return ShowDialog();
		}
	}
}
