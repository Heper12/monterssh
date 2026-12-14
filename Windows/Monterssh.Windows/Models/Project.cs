using System.Text.Json.Serialization;
namespace Monterssh.Windows.Models;
public sealed class Project
{
 public Guid Id { get; set; }=Guid.NewGuid(); public string Name { get; set; }="";
 [JsonPropertyName("username")] public string Username { get; set; }="";
 [JsonPropertyName("host")] public string Host { get; set; }="";
 [JsonPropertyName("path")] public string Path { get; set; }="";
 [JsonPropertyName("port")] public int Port { get; set; }=22;
 [JsonPropertyName("rsa")] public string Rsa { get; set; }="id_rsa";
 [JsonPropertyName("mount_point")] public string MountPoint { get; set; }="";
 public string Group { get; set; }="Работа"; public bool Favorite { get; set; } [JsonPropertyName("host_alias")] public string HostAlias { get; set; }="";
 [JsonIgnore] public string DriveLetter { get; set; }="";
 [JsonIgnore] public bool IsConnected=>!string.IsNullOrWhiteSpace(DriveLetter);
 public Project Copy()=>(Project)MemberwiseClone();
 public void Validate()
 {
  Name=Name.Trim();Username=Username.Trim();Host=Host.Trim().TrimEnd('.');Path=Path.Trim().Replace('/','\\').Trim('\\');MountPoint=MountPoint.Trim().TrimEnd(':').ToUpperInvariant();Rsa=Rsa.Trim();HostAlias=HostAlias.Trim();
  if(string.IsNullOrWhiteSpace(Name))Name=MountPoint;
  if(string.IsNullOrWhiteSpace(Name)||string.IsNullOrWhiteSpace(Username)||string.IsNullOrWhiteSpace(Host))throw new InvalidOperationException("Заполните имя, пользователя и сервер.");
  if(HostAlias.Any(char.IsWhiteSpace)||HostAlias.Contains('\\')||HostAlias.Contains('/'))throw new InvalidOperationException("SSH alias должен быть одним словом.");
  if(Username.Contains('@')||Username.Contains('\\')||Username.Any(char.IsWhiteSpace)||Host.StartsWith('-')||Host.Contains('\\')||Host.Contains('/')||Host.Any(char.IsWhiteSpace))throw new InvalidOperationException("Проверьте формат пользователя и адреса сервера.");
  if(Port is <1 or >65535)throw new InvalidOperationException("Порт должен быть от 1 до 65535.");
  if(MountPoint.Length!=1||MountPoint[0]<'A'||MountPoint[0]>'Z'||MountPoint is "A" or "B" or "C")throw new InvalidOperationException("Выберите свободную букву диска от D: до Z:.");
  if(Path.Split('\\',StringSplitOptions.RemoveEmptyEntries).Any(x=>x is "." or ".."))throw new InvalidOperationException("Путь сервера не должен содержать сегменты . или .. .");
 }
}
