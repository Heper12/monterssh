using Monterssh.Windows.Models;
namespace Monterssh.Windows.ViewModels;
public sealed class ProjectRow
{
 public Project Value{get;} public ProjectRow(Project value,string? drive=null){Value=value;if(drive!=null)Value.DriveLetter=drive;}
 public string Name=>Value.Name; public string HostLabel=>$"{Value.Username}@{Value.Host} · {Value.Group}";
 public string DriveLabel=>Value.MountPoint+":"; public string StatusLabel=>Value.IsConnected?"● Подключён":"○ Отключён";
 public string ActionLabel=>Value.IsConnected?"Отключить":"Подключить"; public string HostAlias=>Value.HostAlias;
}
