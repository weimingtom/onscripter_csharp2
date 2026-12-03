using System;
using System.IO;
using System.Windows.Forms;
using System.Configuration;
using System.Diagnostics;

namespace ONScripter
{
    internal static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
        	//FIXME:
            //System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);
            //ApplicationConfiguration.Initialize();

            var ons = new ONScripterLabel();
            bool hasArchivePath = false;

            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i];
                switch (a)
                {
                    case "-h":
                    case "--help":
                        Console.WriteLine("Usage: ONScripter [options] [root-path]");
                        return;
                    case "-v":
                    case "--version":
                        Console.WriteLine("ONScripter-EN C# port");
                        return;
                    case "-f":
                    case "--font":
                        if (i + 1 < args.Length) ons.setFontFile(args[++i]);
                        break;
                    case "-r":
                    case "--root":
                        if (i + 1 < args.Length) { ons.setArchivePath(args[++i]); hasArchivePath = true; }
                        break;
                    case "-s":
                    case "--save":
                        if (i + 1 < args.Length) ons.setSavePath(args[++i]);
                        break;
                    case "--window":
                        ons.setWindowMode();
                        break;
                    case "--fullscreen":
                        ons.setFullscreenMode();
                        break;
                    case "--window-width":
                        if (i + 1 < args.Length) ons.setPreferredWidth(args[++i]);
                        break;
                    case "--gameid":
                        if (i + 1 < args.Length) ons.setGameIdentifier(args[++i]);
                        break;
                    case "--encoding":
                        if (i + 1 < args.Length)
                        {
                            try { ScriptHandler.script_encoding = System.Text.Encoding.GetEncoding(int.Parse(args[++i])); }
                            catch { }
                        }
                        break;
                    case "--debug":
                        ons.add_debug_level();
                        break;
                    case "--scale":
                        ons.setScaled();
                        break;
                    case "--screenshot":
                        if (i + 1 < args.Length) ons.screenshot_path = args[++i];
                        break;
                    case "--english":
                        ons.setEnglishPreferred();
                        break;
                    case "--japanese":
                        ons.setJapanesePreferred();
                        break;
                    default:
                        if (!a.StartsWith("-") && !hasArchivePath)
                        {
                            ons.setArchivePath(a);
                            hasArchivePath = true;
                        }
                        break;
                }
            }

            if (!hasArchivePath)
            {
                string cwd = Directory.GetCurrentDirectory();
                ons.setArchivePath(cwd);
                ons.setSavePath(cwd);
            }

            // The script must be opened first so that the window can be sized, and
            // the window itself must be created on the UI thread.
            if (ons.open() != 0)
            {
                Console.Error.WriteLine("Failed to open game script.");
                return;
            }
            ons.createWindow();
            var window = SDLWindow.Current;
            if (window == null)
            {
                Console.Error.WriteLine("Failed to create window.");
                return;
            }

            // Run the engine on a worker thread so the WinForms message pump can run.
            var engine = new System.Threading.Thread(() =>
            {
                try
                {
                    if (ons.initSurfaces() != 0)
                    {
                        Console.Error.WriteLine("Failed to initialise ONScripter.");
                        return;
                    }
                    ons.executeLabel();
                }
                catch (OnsError e)
                {
                    Console.Error.WriteLine("Script error: " + e.Message);
                }
                catch (Exception e)
                {
                    Console.Error.WriteLine("Fatal: " + e);
                }
                finally
                {
                	//FIXME:
                	Debug.WriteLine("End of engine Thread");
                	if (false)
                	{
	                    try
	                    {
	                        var w = SDLWindow.Current;
	                        if (w != null && !w.IsDisposed)
	                            w.BeginInvoke((Action)(() => w.Close()));
	                    }
	                    catch { }
                	}
                }
            });
            engine.IsBackground = true;
            engine.SetApartmentState(System.Threading.ApartmentState.STA);
            engine.Start();

            Application.Run(window);
        }
    }
}
