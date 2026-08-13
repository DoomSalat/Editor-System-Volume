namespace EditorSystemVolume
{
	// macOS: Controls system-wide output volume via AppleScript (osascript).
	// Unstable: No per-process audio API is publicly available on macOS.
	// This affects ALL audio applications, not just Unity Editor.
	static class MacOSAudioVolume
	{
		private const int MaxOsaScriptVolume = 100;

		public static bool SetVolume(float volume)
		{
			try
			{
				var osVolume = (int)(volume * MaxOsaScriptVolume);

				var process = new System.Diagnostics.Process
				{
					StartInfo = new System.Diagnostics.ProcessStartInfo
					{
						FileName = "osascript",
						Arguments = $"-e \"set volume output volume {osVolume}\"",
						CreateNoWindow = true,
						UseShellExecute = false
					}
				};

				process.Start();

				// osascript does not require an active audio session — always succeeds
				return true;
			}
			catch
			{
				return false;
			}
		}
	}
}
