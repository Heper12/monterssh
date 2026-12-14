using Monterssh.Windows.Models;
using Monterssh.Windows.Services;
using System.Windows;
using System.Windows.Controls;
namespace Monterssh.Windows.Views;
public partial class ProjectEditor:Window
{
 private readonly Project _source;private readonly WindowsMountService _service=new();
 public Project Result{get;private set;}
 public ProjectEditor(Project project){InitializeComponent();_source=project;Result=project;Heading.Text=string.IsNullOrWhiteSpace(project.Name)?"Новый проект":"Изменить проект";NameBox.Text=project.Name;UserBox.Text=project.Username;HostBox.Text=project.Host;AliasBox.Text=project.HostAlias;PathBox.Text=project.Path;PortBox.Text=project.Port.ToString();KeyBox.Text=project.Rsa;FavoriteBox.IsChecked=project.Favorite;foreach(var x in new[]{"Работа","Личное","Архив"})DriveBox.Items.Add(x);DriveBox.Items.Clear();for(char c='D';c<='Z';c++)DriveBox.Items.Add(c.ToString()+":");DriveBox.Text=project.MountPoint+":";GroupBox.SelectedIndex=project.Group switch{"Личное"=>1,"Архив"=>2,_=>0};}
 private Project Read(){var p=_source.Copy();p.Name=NameBox.Text;p.Username=UserBox.Text;p.Host=HostBox.Text;p.HostAlias=AliasBox.Text;if(p.Host.Contains('@'))throw new InvalidOperationException("В поле сервера укажите только адрес, без пользователя.");p.Path=PathBox.Text;p.Port=int.TryParse(PortBox.Text,out var port)?port:0;p.Rsa=KeyBox.Text;p.MountPoint=DriveBox.Text;p.Group=(GroupBox.SelectedItem as ComboBoxItem)?.Content?.ToString()??"Работа";p.Favorite=FavoriteBox.IsChecked==true;p.Validate();return p;}
 private void Save_Click(object sender,RoutedEventArgs e){try{Result=Read();DialogResult=true;}catch(Exception ex){ErrorText.Text=ex.Message;}}
 private async void Test_Click(object sender,RoutedEventArgs e){try{ErrorText.Text=await _service.TestAsync(Read());}catch(Exception ex){ErrorText.Text=ex.Message;}}
}
