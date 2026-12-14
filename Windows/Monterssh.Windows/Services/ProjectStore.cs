using System.Text.Json;
using System.Text.Json.Serialization;
using System.IO;
using Monterssh.Windows.Models;
namespace Monterssh.Windows.Services;
public sealed class ProjectStore
{
 private static readonly JsonSerializerOptions ReadOptions=new(){PropertyNameCaseInsensitive=true,NumberHandling=JsonNumberHandling.AllowReadingFromString};
 private static readonly JsonSerializerOptions WriteOptions=new(){WriteIndented=true};
 public string DirectoryPath{get;}=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"Monterssh");
 public string ProjectsPath=>Path.Combine(DirectoryPath,"projects.json"); public string EventsPath=>Path.Combine(DirectoryPath,"events.json");
 public List<Project> Load()
 {
  if(!File.Exists(ProjectsPath)) return [];
  var text=File.ReadAllText(ProjectsPath);
  using var doc=JsonDocument.Parse(text);var result=new List<Project>();
  var used=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  foreach(var item in doc.RootElement.EnumerateArray()){var p=JsonSerializer.Deserialize<Project>(item.GetRawText(),ReadOptions)??new Project();if(!item.TryGetProperty("name",out _)&&!item.TryGetProperty("Name",out _))p.Name=p.MountPoint;NormalizeImported(p,used);result.Add(p);}
  return result;
 }
 public static void NormalizeImported(Project p,HashSet<string> used)
 {
  var original=p.MountPoint.Trim();
  if(original.Length==1&&char.IsLetter(original[0])){p.MountPoint=original.ToUpperInvariant();return;}
  if(string.IsNullOrWhiteSpace(p.Name))p.Name=original.Trim('/','\\');
  p.MountPoint="D";
 }
 public void Save(IEnumerable<Project> projects){Directory.CreateDirectory(DirectoryPath);var tmp=ProjectsPath+".tmp";File.WriteAllText(tmp,JsonSerializer.Serialize(projects,WriteOptions));File.Move(tmp,ProjectsPath,true);}
 public List<AppEvent> LoadEvents(){try{return JsonSerializer.Deserialize<List<AppEvent>>(File.ReadAllText(EventsPath))??[];}catch{return [];}}
 public void SaveEvents(IEnumerable<AppEvent> events){Directory.CreateDirectory(DirectoryPath);var tmp=EventsPath+".tmp";File.WriteAllText(tmp,JsonSerializer.Serialize(events.Take(200),WriteOptions));File.Move(tmp,EventsPath,true);}
}
