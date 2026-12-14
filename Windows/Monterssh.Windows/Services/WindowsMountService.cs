using System.Diagnostics;
using System.ComponentModel;
using System.Runtime.InteropServices;
using Monterssh.Windows.Models;
namespace Monterssh.Windows.Services;
public sealed class WindowsMountService
{
 private const int NoError=0;
 [DllImport("mpr.dll",CharSet=CharSet.Unicode)] private static extern int WNetGetConnection(string localName,System.Text.StringBuilder remoteName,ref int length);
 public async Task<Dictionary<string,string>> GetMappingsAsync(CancellationToken token=default)
 {
  return await Task.Run(()=>{
   var found=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
   for(char c='D';c<='Z';c++){var local=$"{c}:";var cap=32768;var buffer=new System.Text.StringBuilder(cap);var code=WNetGetConnection(local,buffer,ref cap);if(code==NoError&&buffer.Length>0)found[local]=buffer.ToString();}
   return found;
  },token);
 }
 public async Task<string> ConnectAsync(Project project,CancellationToken token=default)
 {
  project.Validate();var mappings=await GetMappingsAsync(token);var drive=project.MountPoint+":";
  if(mappings.TryGetValue(drive,out var existing)){if(MatchesProject(project,existing))return drive[..1];drive=FindFree(mappings);if(drive is null)throw new InvalidOperationException("Нет свободных букв диска от D: до Z:. Отключите ненужный сетевой диск.");drive=drive+":";}
  else if(DriveInfo.GetDrives().Any(d=>d.Name.StartsWith(drive,StringComparison.OrdinalIgnoreCase))){var free=FindFree(mappings);if(free is null)throw new InvalidOperationException("Нет свободных букв диска от D: до Z:. Отключите ненужный сетевой диск.");drive=free+":";}
  var remotePath=string.IsNullOrWhiteSpace(project.Path)?"":"\\"+string.Join("\\",project.Path.Split('\\',StringSplitOptions.RemoveEmptyEntries));
  var host=string.IsNullOrWhiteSpace(project.HostAlias)?project.Host:project.HostAlias;
  var defaultKey=string.IsNullOrWhiteSpace(project.Rsa)||project.Rsa.Equals("id_rsa",StringComparison.OrdinalIgnoreCase)||project.Rsa.Equals("id_rsa.pub",StringComparison.OrdinalIgnoreCase);
  if(!defaultKey&&string.IsNullOrWhiteSpace(project.HostAlias))throw new InvalidOperationException("Для нестандартного ключа создайте SSH Host alias в %USERPROFILE%\\.ssh\\config.");
  var keyMode=defaultKey;
  var prefix=keyMode?"sshfs.kr":"sshfs.r";
  var unc=$@"\\{prefix}\{project.Username}@{host}!{project.Port}{remotePath}";
  var result=await RunAsync("net.exe",["use",drive,unc,"/persistent:no"],token,TimeSpan.FromSeconds(45));
  if(result.Code!=0)throw new InvalidOperationException(Explain(result.Output,result.Code));
  mappings=await GetMappingsAsync(token);
  if(!mappings.TryGetValue(drive,out existing)||!MatchesProject(project,existing))throw new InvalidOperationException("Windows сообщил об успехе, но SSHFS-диск не появился.");return drive[..1];
 }
 private static string? FindFree(Dictionary<string,string> mappings){var local=DriveInfo.GetDrives().Select(d=>d.Name.TrimEnd('\\').TrimEnd(':')).ToHashSet(StringComparer.OrdinalIgnoreCase);for(char c='D';c<='Z';c++){var d=c+":";if(!mappings.ContainsKey(d)&&!local.Contains(c.ToString()))return c.ToString();}return null;}
 public static bool MatchesProject(Project p,string remote){var host=string.IsNullOrWhiteSpace(p.HostAlias)?p.Host:p.HostAlias;var root=$"{p.Username}@{host}!{p.Port}";if(!remote.Contains(root,StringComparison.OrdinalIgnoreCase))return false;var path=p.Path.Replace('/','\\').Trim('\\');return path.Length==0||remote.EndsWith("\\"+path,StringComparison.OrdinalIgnoreCase);}
 public async Task DisconnectAsync(string drive,CancellationToken token=default)
 {
  drive=drive.TrimEnd(':').ToUpperInvariant()+":";
  var map=await GetMappingsAsync(token);
  if(!map.TryGetValue(drive,out var remote))return;
  if(!remote.StartsWith(@"\\sshfs",StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Безопасное отключение разрешено только для SSHFS-дисков.");
  var result=await RunAsync("net.exe",["use",drive,"/delete","/y"],token,TimeSpan.FromSeconds(20));
  if(result.Code!=0)throw new InvalidOperationException(Explain(result.Output,result.Code));
  map=await GetMappingsAsync(token);if(map.ContainsKey(drive))throw new InvalidOperationException($"Диск {drive} всё ещё подключён. Закройте открытые файлы и повторите.");
 }
 public async Task<string> TestAsync(Project project,CancellationToken token=default)
 {
  project.Validate();var psi=new ProcessStartInfo("ssh.exe"){UseShellExecute=false,RedirectStandardOutput=true,RedirectStandardError=true,CreateNoWindow=true};psi.ArgumentList.Add("-p");psi.ArgumentList.Add(project.Port.ToString());psi.ArgumentList.Add("-o");psi.ArgumentList.Add("BatchMode=yes");psi.ArgumentList.Add("-o");psi.ArgumentList.Add("ConnectTimeout=10");psi.ArgumentList.Add("-o");psi.ArgumentList.Add("StrictHostKeyChecking=yes");
  if(!string.IsNullOrWhiteSpace(project.Rsa)){var keyName=project.Rsa.EndsWith(".pub",StringComparison.OrdinalIgnoreCase)?project.Rsa[..^4]:project.Rsa;var key=Path.IsPathRooted(keyName)?keyName:Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),".ssh",keyName);if(!File.Exists(key))throw new InvalidOperationException($"SSH-ключ не найден: {key}");psi.ArgumentList.Add("-i");psi.ArgumentList.Add(key);}
  psi.ArgumentList.Add(project.Username+"@"+(string.IsNullOrWhiteSpace(project.HostAlias)?project.Host:project.HostAlias));psi.ArgumentList.Add("exit");
  var r=await RunAsync(psi,token,TimeSpan.FromSeconds(15));if(r.Code!=0)throw new InvalidOperationException(Explain(r.Output,r.Code));return "SSH доступен. Новый ключ хоста нужно заранее проверить командой ssh в PowerShell.";
 }
 private static string Explain(string output,int code)
 {
  if(output.Contains("System error 67",StringComparison.OrdinalIgnoreCase)||output.Contains("network name cannot be found",StringComparison.OrdinalIgnoreCase))return "Не найден SSHFS-Win/WinFsp или сервер недоступен. Проверьте установку WinFsp и SSHFS-Win.";
  if(output.Contains("System error 85",StringComparison.OrdinalIgnoreCase))return "Буква диска уже используется.";
  if(output.Contains("System error 5",StringComparison.OrdinalIgnoreCase))return "Доступ запрещён. Проверьте SSH-ключ и доступ пользователя.";
  if(output.Contains("System error 86",StringComparison.OrdinalIgnoreCase)||output.Contains("System error 1326",StringComparison.OrdinalIgnoreCase))return "SSHFS-Win не принял учётные данные. Проверьте ключ; Windows-версия использует SSH ключ из профиля пользователя.";
  return string.IsNullOrWhiteSpace(output)?$"Команда Windows завершилась с кодом {code}.":output.Trim();
 }
 private static async Task<(int Code,string Output)> RunAsync(string exe,IReadOnlyList<string> args,CancellationToken token,TimeSpan timeout)
 {var psi=new ProcessStartInfo(exe){UseShellExecute=false,RedirectStandardOutput=true,RedirectStandardError=true,CreateNoWindow=true};foreach(var a in args)psi.ArgumentList.Add(a);return await RunAsync(psi,token,timeout);}
 private static async Task<(int Code,string Output)> RunAsync(ProcessStartInfo psi,CancellationToken token,TimeSpan timeout)
 {
  using var process=new Process{StartInfo=psi};try{process.Start();}catch(Win32Exception e){throw new InvalidOperationException($"Не удалось запустить {psi.FileName}. Установите OpenSSH Client, WinFsp и SSHFS-Win. {e.Message}");}
  using var deadline=CancellationTokenSource.CreateLinkedTokenSource(token);deadline.CancelAfter(timeout);
  var stdout=process.StandardOutput.ReadToEndAsync(deadline.Token);var stderr=process.StandardError.ReadToEndAsync(deadline.Token);
  try{await process.WaitForExitAsync(deadline.Token);}catch(OperationCanceledException){try{process.Kill(true);}catch{};throw new InvalidOperationException($"Команда {Path.GetFileName(psi.FileName)} превысила лимит времени.");}
  var output=(await stdout)+"\n"+(await stderr);return(process.ExitCode,output.Length>16000?output[..16000]:output);
 }
}
