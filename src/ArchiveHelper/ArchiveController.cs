using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;
using MediaBrowser.Common.Configuration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Primitives;
using SkiaSharp;

namespace Jellyfin.Plugin.ArchiveHelper;

[ApiController]
[Authorize]
public class ArchiveController : ControllerBase
{
	private const string ThumbSalt = "ArchiveHelper::3f8e2f4a-9c1d-4b7e-8a52-6d1f0c3b7e91";

	private static string _ffmpegPath;

	private IApplicationPaths Paths => ArchiveHelperPlugin.AppPaths;

	private string UploadRoot
	{
		get
		{
			try
			{
				string text = Path.Combine(Paths.PluginConfigurationsPath, "RemoteUploadPlugin.xml");
				if (File.Exists(text))
				{
					XDocument val = XDocument.Load(text);
					XElement val2 = Enumerable.FirstOrDefault<XElement>(((XContainer)val).Descendants(XName.op_Implicit("uploaddir")));
					if (val2 != null && !string.IsNullOrWhiteSpace(val2.Value))
					{
						return val2.Value.Trim();
					}
				}
			}
			catch
			{
			}
			string directoryName = Path.GetDirectoryName(Paths.ProgramDataPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
			return Path.Combine(directoryName, "uploads", "待整理");
		}
	}

	private string LibrariesRoot => Path.Combine(Paths.ProgramDataPath, "root", "default");

	private string TrashRoot
	{
		get
		{
			string directoryName = Path.GetDirectoryName(UploadRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
			return Path.Combine(directoryName, "_已删除");
		}
	}

	private string ThumbCacheDir
	{
		get
		{
			try
			{
				return Path.Combine(Paths.CachePath, "archive_thumbs");
			}
			catch
			{
				return Path.Combine(Path.GetTempPath(), "archive_thumbs");
			}
		}
	}

	private static string Sign(string name)
	{
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Expected O, but got Unknown
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Expected O, but got Unknown
		HMACSHA256 val = new HMACSHA256(Encoding.UTF8.GetBytes("ArchiveHelper::3f8e2f4a-9c1d-4b7e-8a52-6d1f0c3b7e91"));
		try
		{
			byte[] array = ((HashAlgorithm)val).ComputeHash(Encoding.UTF8.GetBytes((name ?? string.Empty).ToLowerInvariant()));
			StringBuilder val2 = new StringBuilder(16);
			for (int i = 0; i < 8; i++)
			{
				val2.Append(array[i].ToString("x2"));
			}
			return ((object)val2).ToString();
		}
		finally
		{
			((global::System.IDisposable)val)?.Dispose();
		}
	}

	private static string KindOf(string ext)
	{
		string text = (ext ?? string.Empty).ToLowerInvariant();
		if (text == ".mp4" || text == ".mkv" || text == ".avi" || text == ".mov" || text == ".webm" || text == ".m4v" || text == ".ts" || text == ".flv" || text == ".wmv")
		{
			return "video";
		}
		if (text == ".jpg" || text == ".jpeg" || text == ".png" || text == ".gif" || text == ".webp" || text == ".bmp" || text == ".heic")
		{
			return "image";
		}
		return "other";
	}

	private static string QuickHash(string path, long size)
	{
		//IL_007d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0084: Expected O, but got Unknown
		try
		{
			FileStream val = File.OpenRead(path);
			try
			{
				SHA256 val2 = SHA256.Create();
				try
				{
					byte[] array = new byte[65536];
					int num = ((Stream)val).Read(array, 0, array.Length);
					((HashAlgorithm)val2).TransformBlock(array, 0, num, (byte[])null, 0);
					if (size > array.Length)
					{
						((Stream)val).Seek(Math.Max(0L, size - array.Length), (SeekOrigin)0);
						int num2 = ((Stream)val).Read(array, 0, array.Length);
						((HashAlgorithm)val2).TransformBlock(array, 0, num2, (byte[])null, 0);
					}
					((HashAlgorithm)val2).TransformFinalBlock(array, 0, 0);
					StringBuilder val3 = new StringBuilder(64);
					byte[] hash = ((HashAlgorithm)val2).Hash;
					foreach (byte b in hash)
					{
						val3.Append(b.ToString("x2"));
					}
					return ((object)val3).ToString();
				}
				finally
				{
					((global::System.IDisposable)val2)?.Dispose();
				}
			}
			finally
			{
				((global::System.IDisposable)val)?.Dispose();
			}
		}
		catch
		{
			return null;
		}
	}

	[HttpGet("archive/items")]
	public ActionResult GetItems()
	{
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Expected O, but got Unknown
		//IL_01b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b8: Unknown result type (might be due to invalid IL or missing references)
		string uploadRoot = UploadRoot;
		List<object> val = new List<object>();
		Dictionary<string, string> val2 = new Dictionary<string, string>((IEqualityComparer<string>)(object)StringComparer.OrdinalIgnoreCase);
		if (Directory.Exists(uploadRoot))
		{
			DirectoryInfo val3 = new DirectoryInfo(uploadRoot);
			List<FileInfo> val4 = Enumerable.ToList<FileInfo>((global::System.Collections.Generic.IEnumerable<FileInfo>)Enumerable.OrderByDescending<FileInfo, global::System.DateTime>((global::System.Collections.Generic.IEnumerable<FileInfo>)val3.GetFiles(), (Func<FileInfo, global::System.DateTime>)((FileInfo x) => ((FileSystemInfo)x).LastWriteTimeUtc)));
			int num = 0;
			global::System.Collections.Generic.IEnumerator<IGrouping<long, FileInfo>> enumerator = Enumerable.Where<IGrouping<long, FileInfo>>(Enumerable.GroupBy<FileInfo, long>((global::System.Collections.Generic.IEnumerable<FileInfo>)val4, (Func<FileInfo, long>)((FileInfo f) => f.Length)), (Func<IGrouping<long, FileInfo>, bool>)((IGrouping<long, FileInfo> g) => Enumerable.Count<FileInfo>((global::System.Collections.Generic.IEnumerable<FileInfo>)g) > 1)).GetEnumerator();
			try
			{
				while (((global::System.Collections.IEnumerator)enumerator).MoveNext())
				{
					IGrouping<long, FileInfo> current = enumerator.Current;
					global::System.Collections.Generic.IEnumerator<IGrouping<string, FileInfo>> enumerator2 = Enumerable.Where<IGrouping<string, FileInfo>>(Enumerable.GroupBy<FileInfo, string>((global::System.Collections.Generic.IEnumerable<FileInfo>)current, (Func<FileInfo, string>)((FileInfo f) => QuickHash(((FileSystemInfo)f).FullName, f.Length) ?? ("size:" + ((FileSystemInfo)f).Name))), (Func<IGrouping<string, FileInfo>, bool>)((IGrouping<string, FileInfo> h) => Enumerable.Count<FileInfo>((global::System.Collections.Generic.IEnumerable<FileInfo>)h) > 1)).GetEnumerator();
					try
					{
						while (((global::System.Collections.IEnumerator)enumerator2).MoveNext())
						{
							IGrouping<string, FileInfo> current2 = enumerator2.Current;
							num++;
							string text = "d" + num;
							global::System.Collections.Generic.IEnumerator<FileInfo> enumerator3 = ((global::System.Collections.Generic.IEnumerable<FileInfo>)current2).GetEnumerator();
							try
							{
								while (((global::System.Collections.IEnumerator)enumerator3).MoveNext())
								{
									FileInfo current3 = enumerator3.Current;
									val2[((FileSystemInfo)current3).Name] = text;
								}
							}
							finally
							{
								((global::System.IDisposable)enumerator3)?.Dispose();
							}
						}
					}
					finally
					{
						((global::System.IDisposable)enumerator2)?.Dispose();
					}
				}
			}
			finally
			{
				((global::System.IDisposable)enumerator)?.Dispose();
			}
			Enumerator<FileInfo> enumerator4 = val4.GetEnumerator();
			try
			{
				while (enumerator4.MoveNext())
				{
					FileInfo current4 = enumerator4.Current;
					val.Add((object)new
					{
						name = ((FileSystemInfo)current4).Name,
						size = current4.Length,
						sizeText = ((current4.Length > 1048576) ? (Math.Round((double)current4.Length / 1048576.0, 1) + " MB") : (Math.Round((double)current4.Length / 1024.0, 0) + " KB")),
						mtime = ((FileSystemInfo)current4).LastWriteTime.ToString("MM-dd HH:mm"),
						kind = KindOf(((FileSystemInfo)current4).Extension),
						dupid = (val2.ContainsKey(((FileSystemInfo)current4).Name) ? val2[((FileSystemInfo)current4).Name] : null),
						thumb = "/archive/thumb?name=" + Uri.EscapeDataString(((FileSystemInfo)current4).Name) + "&sig=" + Sign(((FileSystemInfo)current4).Name)
					});
				}
			}
			finally
			{
				((global::System.IDisposable)enumerator4/*cast due to .constrained prefix*/).Dispose();
			}
		}
		return (ActionResult)(object)((ControllerBase)this).Ok((object)new
		{
			uploadDir = uploadRoot,
			count = val.Count,
			dupCount = val2.Count,
			dupGroups = Enumerable.Count<string>(Enumerable.Distinct<string>((global::System.Collections.Generic.IEnumerable<string>)val2.Values)),
			items = val
		});
	}

	[HttpGet("archive/targets")]
	public ActionResult GetTargets()
	{
		List<object> val = new List<object>();
		if (Directory.Exists(LibrariesRoot))
		{
			IOrderedEnumerable<string> val2 = Enumerable.OrderBy<string, string>(Enumerable.Where<string>((global::System.Collections.Generic.IEnumerable<string>)Directory.GetDirectories(LibrariesRoot), (Func<string, bool>)((string d) => !Path.GetFileName(d).Equals("上传待整理", (StringComparison)5))), (Func<string, string>)((string d) => Path.GetFileName(d)), (IComparer<string>)(object)StringComparer.Ordinal);
			global::System.Collections.Generic.IEnumerator<string> enumerator = ((global::System.Collections.Generic.IEnumerable<string>)val2).GetEnumerator();
			try
			{
				while (((global::System.Collections.IEnumerator)enumerator).MoveNext())
				{
					string current = enumerator.Current;
					string fileName = Path.GetFileName(current);
					string text = null;
					try
					{
						string text2 = Path.Combine(current, "options.xml");
						if (File.Exists(text2))
						{
							XDocument val3 = XDocument.Load(text2);
							XElement val4 = Enumerable.FirstOrDefault<XElement>(((XContainer)val3).Descendants(XName.op_Implicit("Path")));
							if (val4 != null)
							{
								text = val4.Value;
							}
						}
					}
					catch
					{
					}
					val.Add((object)new
					{
						name = fileName,
						path = text,
						ready = (text != null && Directory.Exists(text))
					});
				}
			}
			finally
			{
				((global::System.IDisposable)enumerator)?.Dispose();
			}
		}
		return (ActionResult)(object)((ControllerBase)this).Ok((object)new
		{
			targets = val
		});
	}

	[AllowAnonymous]
	[HttpGet("archive/thumb")]
	public ActionResult GetThumb([FromQuery] string name, [FromQuery] string sig)
	{
		//IL_00df: Unknown result type (might be due to invalid IL or missing references)
		//IL_016c: Unknown result type (might be due to invalid IL or missing references)
		if (string.IsNullOrWhiteSpace(name))
		{
			return (ActionResult)(object)((ControllerBase)this).BadRequest();
		}
		string fileName = Path.GetFileName(name);
		if (!string.Equals(fileName, name, (StringComparison)4) || !string.Equals(sig, Sign(fileName), (StringComparison)5))
		{
			return (ActionResult)(object)((ControllerBase)this).Unauthorized();
		}
		string text = Path.Combine(UploadRoot, fileName);
		if (!File.Exists(text))
		{
			return (ActionResult)(object)((ControllerBase)this).NotFound();
		}
		string text2 = Path.GetExtension(text).ToLowerInvariant();
		string text3 = KindOf(text2);
		if (text3 == "video")
		{
			try
			{
				string text4 = VideoThumb(text, 400);
				if (text4 == null)
				{
					return (ActionResult)(object)((ControllerBase)this).NotFound();
				}
				((ControllerBase)this).Response.Headers["Cache-Control"] = StringValues.op_Implicit("private, max-age=900");
				return (ActionResult)(object)((ControllerBase)this).File(File.ReadAllBytes(text4), "image/jpeg");
			}
			catch
			{
				return (ActionResult)(object)((ControllerBase)this).NotFound();
			}
		}
		if (text3 != "image")
		{
			return (ActionResult)(object)((ControllerBase)this).NotFound();
		}
		try
		{
			MemoryStream val = MakeThumb(text, 400);
			try
			{
				if (val == null)
				{
					return (ActionResult)(object)((ControllerBase)this).NotFound();
				}
				((ControllerBase)this).Response.Headers["Cache-Control"] = StringValues.op_Implicit("private, max-age=900");
				return (ActionResult)(object)((ControllerBase)this).File(val.ToArray(), "image/jpeg");
			}
			finally
			{
				((global::System.IDisposable)val)?.Dispose();
			}
		}
		catch
		{
			return (ActionResult)(object)((ControllerBase)this).PhysicalFile(text, (text2 == ".png") ? "image/png" : "image/jpeg");
		}
	}

	private static MemoryStream MakeThumb(string path, int max)
	{
		//IL_008b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0092: Unknown result type (might be due to invalid IL or missing references)
		//IL_00de: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e5: Expected O, but got Unknown
		SKBitmap val = SKBitmap.Decode(path);
		try
		{
			if (val == null || val.Width <= 0 || val.Height <= 0)
			{
				return null;
			}
			int num = Math.Max(val.Width, val.Height);
			double num2 = ((num > max) ? ((double)max / (double)num) : 1.0);
			int num3 = Math.Max(1, (int)Math.Round((double)val.Width * num2));
			int num4 = Math.Max(1, (int)Math.Round((double)val.Height * num2));
			SKBitmap val2 = val.Resize(new SKSizeI(num3, num4), new SKSamplingOptions((SKFilterMode)1, (SKMipmapMode)0));
			try
			{
				if (val2 == null)
				{
					return null;
				}
				SKImage val3 = SKImage.FromBitmap(val2);
				try
				{
					SKData val4 = val3.Encode((SKEncodedImageFormat)3, 78);
					try
					{
						if (val4 == null)
						{
							return null;
						}
						return new MemoryStream(val4.ToArray());
					}
					finally
					{
						((global::System.IDisposable)val4)?.Dispose();
					}
				}
				finally
				{
					((global::System.IDisposable)val3)?.Dispose();
				}
			}
			finally
			{
				((global::System.IDisposable)val2)?.Dispose();
			}
		}
		finally
		{
			((global::System.IDisposable)val)?.Dispose();
		}
	}

	private string FindFfmpeg()
	{
		//IL_018d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0192: Unknown result type (might be due to invalid IL or missing references)
		if (_ffmpegPath != null)
		{
			return (_ffmpegPath.Length == 0) ? null : _ffmpegPath;
		}
		_ffmpegPath = string.Empty;
		List<string> val = new List<string>();
		try
		{
			string directoryName = Path.GetDirectoryName(Paths.ProgramDataPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
			if (!string.IsNullOrEmpty(directoryName))
			{
				val.Add(Path.Combine(directoryName, "ffmpeg.exe"));
				val.Add(Path.Combine(directoryName, "ffmpeg", "ffmpeg.exe"));
			}
		}
		catch
		{
		}
		try
		{
			string text = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
			string[] array = text.Split(new char[1] { ';' }, (StringSplitOptions)1);
			foreach (string text2 in array)
			{
				if (!string.IsNullOrWhiteSpace(text2))
				{
					val.Add(Path.Combine(text2.Trim(), "ffmpeg.exe"));
				}
			}
		}
		catch
		{
		}
		try
		{
			string text3 = Path.Combine(Environment.GetFolderPath((SpecialFolder)28), "Microsoft", "WinGet", "Packages");
			if (Directory.Exists(text3))
			{
				string[] directories = Directory.GetDirectories(text3, "Gyan.FFmpeg*");
				foreach (string text4 in directories)
				{
					val.AddRange((global::System.Collections.Generic.IEnumerable<string>)Directory.GetFiles(text4, "ffmpeg.exe", (SearchOption)1));
				}
			}
		}
		catch
		{
		}
		Enumerator<string> enumerator = val.GetEnumerator();
		try
		{
			while (enumerator.MoveNext())
			{
				string current = enumerator.Current;
				try
				{
					if (!string.IsNullOrWhiteSpace(current) && File.Exists(current))
					{
						_ffmpegPath = current;
						return current;
					}
				}
				catch
				{
				}
			}
		}
		finally
		{
			((global::System.IDisposable)enumerator/*cast due to .constrained prefix*/).Dispose();
		}
		return null;
	}

	private static bool ExtractFrame(string ffmpeg, string src, string dst, int ss)
	{
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0068: Expected O, but got Unknown
		//IL_00c1: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			string text = string.Concat(new string[7]
			{
				"-hide_banner -loglevel error -y -ss ",
				ss.ToString(),
				" -i \"",
				src,
				"\" -frames:v 1 -vf scale=400:-2 \"",
				dst,
				"\""
			});
			ProcessStartInfo val = new ProcessStartInfo(ffmpeg, text)
			{
				UseShellExecute = false,
				CreateNoWindow = true,
				RedirectStandardError = true,
				RedirectStandardOutput = true
			};
			Process val2 = Process.Start(val);
			try
			{
				if (val2 == null)
				{
					return false;
				}
				val2.BeginErrorReadLine();
				if (!val2.WaitForExit(20000))
				{
					try
					{
						val2.Kill(true);
					}
					catch
					{
					}
					return false;
				}
				return val2.ExitCode == 0 && File.Exists(dst) && new FileInfo(dst).Length > 0;
			}
			finally
			{
				((global::System.IDisposable)val2)?.Dispose();
			}
		}
		catch
		{
			return false;
		}
	}

	private string VideoThumb(string full, int max)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Expected O, but got Unknown
		//IL_009e: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a5: Expected O, but got Unknown
		//IL_010f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0151: Unknown result type (might be due to invalid IL or missing references)
		//IL_0156: Unknown result type (might be due to invalid IL or missing references)
		FileInfo val = new FileInfo(full);
		if (!((FileSystemInfo)val).Exists)
		{
			return null;
		}
		string thumbCacheDir = ThumbCacheDir;
		Directory.CreateDirectory(thumbCacheDir);
		string text = string.Concat(new string[5]
		{
			full.ToLowerInvariant(),
			"|",
			val.Length.ToString(),
			"|",
			((FileSystemInfo)val).LastWriteTimeUtc.Ticks.ToString()
		});
		SHA256 val2 = SHA256.Create();
		string text2;
		try
		{
			byte[] array = ((HashAlgorithm)val2).ComputeHash(Encoding.UTF8.GetBytes(text));
			StringBuilder val3 = new StringBuilder(32);
			for (int i = 0; i < 16; i++)
			{
				val3.Append(array[i].ToString("x2"));
			}
			text2 = ((object)val3).ToString();
		}
		finally
		{
			((global::System.IDisposable)val2)?.Dispose();
		}
		string text3 = Path.Combine(thumbCacheDir, text2 + ".jpg");
		if (File.Exists(text3) && new FileInfo(text3).Length > 1024)
		{
			return text3;
		}
		string text4 = FindFfmpeg();
		if (text4 == null)
		{
			return null;
		}
		Guid val4 = Guid.NewGuid();
		string text5 = Path.Combine(thumbCacheDir, val4.ToString("N") + ".png");
		if (!ExtractFrame(text4, full, text5, 3) && !ExtractFrame(text4, full, text5, 0))
		{
			try
			{
				if (File.Exists(text5))
				{
					File.Delete(text5);
				}
			}
			catch
			{
			}
			return null;
		}
		try
		{
			MemoryStream val5 = MakeThumb(text5, max);
			try
			{
				if (val5 == null)
				{
					return null;
				}
				File.WriteAllBytes(text3, val5.ToArray());
				return text3;
			}
			finally
			{
				((global::System.IDisposable)val5)?.Dispose();
			}
		}
		finally
		{
			try
			{
				File.Delete(text5);
			}
			catch
			{
			}
		}
	}

	[HttpPost("archive/move")]
	public ActionResult Move([FromBody] MoveRequest req)
	{
		//IL_0169: Unknown result type (might be due to invalid IL or missing references)
		//IL_016e: Unknown result type (might be due to invalid IL or missing references)
		if (req == null || req.Files == null || req.Files.Count == 0)
		{
			return (ActionResult)(object)((ControllerBase)this).BadRequest((object)new
			{
				message = "没有选择文件"
			});
		}
		if (string.IsNullOrWhiteSpace(req.Target))
		{
			return (ActionResult)(object)((ControllerBase)this).BadRequest((object)new
			{
				message = "没有选择目标分类"
			});
		}
		string fileName = Path.GetFileName(req.Target.Trim());
		string text = Path.Combine(LibrariesRoot, fileName);
		string text2 = Path.Combine(text, "options.xml");
		if (!File.Exists(text2))
		{
			return (ActionResult)(object)((ControllerBase)this).BadRequest((object)new
			{
				message = "目标分类不存在：" + fileName
			});
		}
		string text3 = null;
		try
		{
			XDocument val = XDocument.Load(text2);
			XElement val2 = Enumerable.FirstOrDefault<XElement>(((XContainer)val).Descendants(XName.op_Implicit("Path")));
			if (val2 != null)
			{
				text3 = val2.Value;
			}
		}
		catch
		{
		}
		if (string.IsNullOrEmpty(text3))
		{
			return (ActionResult)(object)((ControllerBase)this).BadRequest((object)new
			{
				message = "该分类没有配置路径"
			});
		}
		if (!Directory.Exists(text3))
		{
			return (ActionResult)(object)((ControllerBase)this).BadRequest((object)new
			{
				message = "目标目录不可用（盘未连接？）：" + text3
			});
		}
		string uploadRoot = UploadRoot;
		List<string> val3 = new List<string>();
		List<object> val4 = new List<object>();
		Enumerator<string> enumerator = req.Files.GetEnumerator();
		try
		{
			while (enumerator.MoveNext())
			{
				string current = enumerator.Current;
				if (string.IsNullOrWhiteSpace(current))
				{
					continue;
				}
				string fileName2 = Path.GetFileName(current);
				if (string.IsNullOrEmpty(fileName2) || fileName2 != current)
				{
					val4.Add((object)new
					{
						name = current,
						reason = "非法文件名"
					});
					continue;
				}
				string text4 = Path.Combine(uploadRoot, fileName2);
				if (!File.Exists(text4))
				{
					val4.Add((object)new
					{
						name = fileName2,
						reason = "源文件不存在"
					});
					continue;
				}
				try
				{
					string text5 = Path.Combine(text3, fileName2);
					if (File.Exists(text5))
					{
						string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(fileName2);
						string extension = Path.GetExtension(fileName2);
						text5 = Path.Combine(text3, fileNameWithoutExtension + "_" + global::System.DateTime.Now.ToString("HHmmss") + extension);
					}
					File.Move(text4, text5);
					val3.Add(fileName2);
				}
				catch (global::System.Exception ex)
				{
					val4.Add((object)new
					{
						name = fileName2,
						reason = ex.Message
					});
				}
			}
		}
		finally
		{
			((global::System.IDisposable)enumerator/*cast due to .constrained prefix*/).Dispose();
		}
		return (ActionResult)(object)((ControllerBase)this).Ok((object)new
		{
			moved = val3.Count,
			failed = val4.Count,
			target = fileName,
			destPath = text3,
			details = val4
		});
	}

	[HttpPost("archive/delete")]
	public ActionResult Delete([FromBody] MoveRequest req)
	{
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		if (req == null || req.Files == null || req.Files.Count == 0)
		{
			return (ActionResult)(object)((ControllerBase)this).BadRequest((object)new
			{
				message = "没有选择文件"
			});
		}
		string trashRoot = TrashRoot;
		Directory.CreateDirectory(trashRoot);
		List<string> val = new List<string>();
		List<object> val2 = new List<object>();
		Enumerator<string> enumerator = req.Files.GetEnumerator();
		try
		{
			while (enumerator.MoveNext())
			{
				string current = enumerator.Current;
				if (string.IsNullOrWhiteSpace(current))
				{
					continue;
				}
				string fileName = Path.GetFileName(current);
				if (string.IsNullOrEmpty(fileName) || fileName != current)
				{
					val2.Add((object)new
					{
						name = current,
						reason = "非法文件名"
					});
					continue;
				}
				string text = Path.Combine(UploadRoot, fileName);
				if (!File.Exists(text))
				{
					val2.Add((object)new
					{
						name = fileName,
						reason = "源文件不存在"
					});
					continue;
				}
				try
				{
					string text2 = Path.Combine(trashRoot, fileName);
					if (File.Exists(text2))
					{
						string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(fileName);
						string extension = Path.GetExtension(fileName);
						text2 = Path.Combine(trashRoot, fileNameWithoutExtension + "_" + global::System.DateTime.Now.ToString("HHmmss") + extension);
					}
					File.Move(text, text2);
					val.Add(fileName);
				}
				catch (global::System.Exception ex)
				{
					val2.Add((object)new
					{
						name = fileName,
						reason = ex.Message
					});
				}
			}
		}
		finally
		{
			((global::System.IDisposable)enumerator/*cast due to .constrained prefix*/).Dispose();
		}
		return (ActionResult)(object)((ControllerBase)this).Ok((object)new
		{
			deleted = val.Count,
			failed = val2.Count,
			details = val2
		});
	}

	[HttpGet("archive/deleted")]
	public ActionResult GetDeleted()
	{
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		string trashRoot = TrashRoot;
		List<object> val = new List<object>();
		long num = 0L;
		if (Directory.Exists(trashRoot))
		{
			global::System.Collections.Generic.IEnumerator<FileInfo> enumerator = ((global::System.Collections.Generic.IEnumerable<FileInfo>)Enumerable.OrderByDescending<FileInfo, global::System.DateTime>((global::System.Collections.Generic.IEnumerable<FileInfo>)new DirectoryInfo(trashRoot).GetFiles(), (Func<FileInfo, global::System.DateTime>)((FileInfo x) => ((FileSystemInfo)x).LastWriteTimeUtc))).GetEnumerator();
			try
			{
				while (((global::System.Collections.IEnumerator)enumerator).MoveNext())
				{
					FileInfo current = enumerator.Current;
					num += current.Length;
					val.Add((object)new
					{
						name = ((FileSystemInfo)current).Name,
						size = current.Length,
						sizeText = ((current.Length > 1048576) ? (Math.Round((double)current.Length / 1048576.0, 1) + " MB") : (Math.Round((double)current.Length / 1024.0, 0) + " KB")),
						mtime = ((FileSystemInfo)current).LastWriteTime.ToString("MM-dd HH:mm"),
						kind = KindOf(((FileSystemInfo)current).Extension)
					});
				}
			}
			finally
			{
				((global::System.IDisposable)enumerator)?.Dispose();
			}
		}
		return (ActionResult)(object)((ControllerBase)this).Ok((object)new
		{
			count = val.Count,
			totalSize = num,
			items = val
		});
	}

	[HttpPost("archive/restore")]
	public ActionResult Restore([FromBody] MoveRequest req)
	{
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_0090: Unknown result type (might be due to invalid IL or missing references)
		//IL_0095: Unknown result type (might be due to invalid IL or missing references)
		string trashRoot = TrashRoot;
		if (!Directory.Exists(trashRoot))
		{
			return (ActionResult)(object)((ControllerBase)this).Ok((object)new
			{
				restored = 0,
				failed = 0
			});
		}
		List<string> val = ((req != null && req.Files != null && req.Files.Count > 0) ? req.Files : Enumerable.ToList<string>(Enumerable.Select<FileInfo, string>((global::System.Collections.Generic.IEnumerable<FileInfo>)new DirectoryInfo(trashRoot).GetFiles(), (Func<FileInfo, string>)((FileInfo f) => ((FileSystemInfo)f).Name))));
		List<string> val2 = new List<string>();
		List<object> val3 = new List<object>();
		Enumerator<string> enumerator = val.GetEnumerator();
		try
		{
			while (enumerator.MoveNext())
			{
				string current = enumerator.Current;
				if (string.IsNullOrWhiteSpace(current))
				{
					continue;
				}
				string fileName = Path.GetFileName(current);
				if (string.IsNullOrEmpty(fileName) || fileName != current)
				{
					val3.Add((object)new
					{
						name = current,
						reason = "非法文件名"
					});
					continue;
				}
				string text = Path.Combine(trashRoot, fileName);
				if (!File.Exists(text))
				{
					val3.Add((object)new
					{
						name = fileName,
						reason = "回收站里没有这个文件"
					});
					continue;
				}
				try
				{
					string text2 = Path.Combine(UploadRoot, fileName);
					if (File.Exists(text2))
					{
						string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(fileName);
						string extension = Path.GetExtension(fileName);
						text2 = Path.Combine(UploadRoot, fileNameWithoutExtension + "_" + global::System.DateTime.Now.ToString("HHmmss") + extension);
					}
					File.Move(text, text2);
					val2.Add(fileName);
				}
				catch (global::System.Exception ex)
				{
					val3.Add((object)new
					{
						name = fileName,
						reason = ex.Message
					});
				}
			}
		}
		finally
		{
			((global::System.IDisposable)enumerator/*cast due to .constrained prefix*/).Dispose();
		}
		return (ActionResult)(object)((ControllerBase)this).Ok((object)new
		{
			restored = val2.Count,
			failed = val3.Count,
			details = val3
		});
	}
}
