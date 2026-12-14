namespace Monterssh.Windows.Models;
public sealed record AppEvent(DateTime Time,string Title,string Details,bool Failed=false);
