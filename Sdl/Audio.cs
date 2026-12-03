using System;
using System.IO;
using System.Runtime.InteropServices;

namespace ONScripter
{
    /// <summary>
    /// Small audio backend built on the Windows MCI API.  It provides the subset
    /// of SDL_mixer/SMPEG functionality that the engine needs: one streaming
    /// music track, several wave channels and volume control.
    /// </summary>
    public static class Audio
    {
        [DllImport("winmm.dll", CharSet = CharSet.Unicode)]
        static extern int mciSendString(string command, System.Text.StringBuilder ret, int retLen, IntPtr hwnd);

        static bool available = true;
        const int MAX_CHANNELS = 64;
        static readonly string[] aliases = new string[MAX_CHANNELS];
        static bool music_playing;
        static string music_alias;
        static int music_volume = 100;

        static int Mci(string command)
        {
            if (!available) return 1;
            try { return mciSendString(command, null, 0, IntPtr.Zero); }
            catch { available = false; return 1; }
        }

        static string MciQuery(string command)
        {
            if (!available) return "";
            try
            {
                var sb = new System.Text.StringBuilder(256);
                mciSendString(command, sb, sb.Capacity, IntPtr.Zero);
                return sb.ToString();
            }
            catch { return ""; }
        }

        public static void Init() { }

        public static void Quit()
        {
            StopMusic();
            for (int i = 0; i < MAX_CHANNELS; i++) StopChannel(i);
        }

        // ---- music ---------------------------------------------------------
        public static bool PlayMusic(string filename, bool loop)
        {
            StopMusic();
            if (!File.Exists(filename))
            {
                // try common extensions
                string alt = null;
                foreach (var ext in new[] { ".ogg", ".mp3", ".wav", ".mid" })
                {
                    if (File.Exists(filename + ext)) { alt = filename + ext; break; }
                }
                if (alt == null) return false;
                filename = alt;
            }
            string alias = "onsmusic";
            int rc = Mci("open \"" + filename + "\" type mpegvideo alias " + alias + "");
            if (rc != 0) rc = Mci("open \"" + filename + "\" alias " + alias + "");
            if (rc != 0) return false;
            music_alias = alias;
            SetMusicVolume(music_volume);
            Mci(loop ? "play " + alias + " repeat" : "play " + alias + "");
            music_playing = true;
            return true;
        }

        public static void StopMusic()
        {
            if (music_alias != null)
            {
                Mci("stop " + music_alias + "");
                Mci("close " + music_alias + "");
                music_alias = null;
            }
            music_playing = false;
        }

        public static void FadeoutMusic(int milliseconds)
        {
            // MCI has no portable fade; approximate by stopping after a short delay
            StopMusic();
        }

        public static void FadeinMusic(int milliseconds)
        {
            if (music_alias != null) Mci("play " + music_alias + "");
        }

        public static bool MusicPlaying()
        {
            if (music_alias == null) return false;
            string mode = MciQuery("status " + music_alias + " mode");
            music_playing = mode.Trim().Equals("playing", StringComparison.OrdinalIgnoreCase);
            return music_playing;
        }

        public static void SetMusicVolume(int volume)
        {
        	if (volume < 0) music_volume = 0;
		    if (volume > 100) music_volume = 100;
		    else music_volume = volume;
		    
            if (music_alias != null)
            	Mci("setaudio " + music_alias + " volume to " + (music_volume * 10) + "");
        }

        // ---- wave channels -------------------------------------------------
        public static int PlayChannel(string filename, int channel, bool loop)
        {
            if (channel < 0 || channel >= MAX_CHANNELS) return -1;
            StopChannel(channel);
            if (!File.Exists(filename)) return -1;

            string alias = "onsch" + channel;
            int rc = Mci("open \"" + filename + "\" type waveaudio alias " + alias + "");
            if (rc != 0) rc = Mci("open \"" + filename + "\" alias " + alias + "");
            if (rc != 0) return -1;
            aliases[channel] = alias;
            Mci(loop ? "play " + alias + " repeat" : "play " + alias + "");
            return 0;
        }

        public static void StopChannel(int channel)
        {
            if (channel < 0 || channel >= MAX_CHANNELS) return;
            if (aliases[channel] != null)
            {
                Mci("stop " + aliases[channel] + "");
                Mci("close " + aliases[channel] + "");
                aliases[channel] = null;
            }
        }

        public static void StopAllChannels()
        {
            for (int i = 0; i < MAX_CHANNELS; i++) StopChannel(i);
        }

        public static void SetChannelVolume(int channel, int volume)
        {
            if (channel < 0 || channel >= MAX_CHANNELS || aliases[channel] == null) return;
            int v = 0;
            if (volume < 0) {
            	v = 0;
            } else if (volume > 100) {
            	v = 100;
            } else {
            	v = volume;
            }
            Mci("setaudio " + aliases[channel] + " volume to " + v * 10 + "");
        }
    }
}
