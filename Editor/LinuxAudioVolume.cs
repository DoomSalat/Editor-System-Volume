namespace EditorSystemVolume
{
	// Linux: Controls per-process volume via pactl (PulseAudio / PipeWire with pipewire-pulse).
	// Unstable: Requires pactl to be installed and a PulseAudio-compatible daemon to be running.
	// Unstable: Parsing pactl output is fragile and may break across versions or locales.
	// Unstable: PipeWire compatibility depends on pipewire-pulse being active as a drop-in.
	static class LinuxAudioVolume
	{
		private const string PactlExecutable = "pactl";
		private const string ListSinkInputsArg = "list sink-inputs";
		private const string SinkInputPrefix = "Sink Input #";

		public static bool SetVolume(float volume)
		{
			var sinkInputId = FindSinkInputId(System.Diagnostics.Process.GetCurrentProcess().Id);

			if (sinkInputId < 0)
				return false;

			var percentage = (int)(volume * 100);

			try
			{
				var process = new System.Diagnostics.Process
				{
					StartInfo = new System.Diagnostics.ProcessStartInfo
					{
						FileName = PactlExecutable,
						Arguments = $"set-sink-input-volume {sinkInputId} {percentage}%",
						CreateNoWindow = true,
						UseShellExecute = false
					}
				};

				process.Start();
				return true;
			}
			catch
			{
				return false;
			}
		}

		// Unstable: pactl output format may vary between versions and system locales.
		private static int FindSinkInputId(int processId)
		{
			try
			{
				var listProcess = new System.Diagnostics.Process
				{
					StartInfo = new System.Diagnostics.ProcessStartInfo
					{
						FileName = PactlExecutable,
						Arguments = ListSinkInputsArg,
						CreateNoWindow = true,
						UseShellExecute = false,
						RedirectStandardOutput = true
					}
				};

				listProcess.Start();
				var output = listProcess.StandardOutput.ReadToEnd();
				listProcess.WaitForExit();

				return ParseSinkInputId(output, processId);
			}
			catch
			{
				return -1;
			}
		}

		private static int ParseSinkInputId(string output, int processId)
		{
			var lines = output.Split('\n');
			var currentId = -1;
			var pidToken = $"application.process.id = \"{processId}\"";

			foreach (var line in lines)
			{
				if (line.StartsWith(SinkInputPrefix))
				{
					var idString = line.Substring(SinkInputPrefix.Length).Trim();
					int.TryParse(idString, out currentId);
				}
				else if (line.Contains(pidToken))
				{
					return currentId;
				}
			}

			return -1;
		}
	}
}
