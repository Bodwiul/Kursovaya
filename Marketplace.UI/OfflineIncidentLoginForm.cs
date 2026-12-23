using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using Marketplace.Data.Entities;
using Marketplace.Services;

namespace Marketplace.UI;

/// <summary>Отдельная точка входа; не использует AppServices и центральную БД.</summary>
public sealed class OfflineIncidentLoginForm : BaseForm
{
    private readonly ComboBox _node;
    private readonly TextBox _email, _password;
    private readonly Button _login;
    public OfflineIncidentLoginForm() : base("Автономный вход", 600, 440)
    {
        Lbl(this,"Рабочее место ИТ-администратора",30,80,540,true);
        Lbl(this,"Подсистема",30,120,540);
        _node=Combo(this,30,146,540,"Каталог","Аналитика");
        Lbl(this,"Email",30,183,540);
        _email=Txt(this,30,208,540,"Электронная почта сотрудника");
        Lbl(this,"Пароль",30,245,540);
        _password=Txt(this,30,270,540,"Пароль",pwd:true);
        Lbl(this,"Используются последние синхронизированные права. Доступны только инциденты.",30,307,540,false,Muted,46);
        _login=Btn(this,"Войти в локальную БД",30,365,340,true,Async(LoginAsync),40);
        Btn(this,"Выход",390,365,180,false,(s,e)=>Close(),40);
        AcceptButton=_login;
    }
    private async Task LoginAsync()
    {
        _login.Enabled=false;
        try
        {
            var service=new OfflineIncidentService(_node.SelectedIndex==0 ? "CATALOG" : "ANALYTICS");
            var user=await service.LoginAsync(_email.Text,_password.Text);
            _password.Clear();
            using var work=new OfflineIncidentsForm(service,user);
            Hide();
            try { work.ShowDialog(); }
            finally { Show(); Activate(); }
        }
        finally { _password.Clear(); _login.Enabled=true; }
    }
}

internal sealed class OfflineIncidentsForm : BaseForm
{
    private readonly OfflineIncidentService _service;
    private readonly OfflineIncidentService.Session _user;
    private readonly DataGridView _grid;
    private readonly ComboBox _type;
    private readonly TextBox _description,_cause,_measures;
    private readonly Label _selected;
    private readonly Button _save,_close,_create,_refresh;
    private bool _busy;
    internal OfflineIncidentsForm(OfflineIncidentService service,OfflineIncidentService.Session user)
        : base("Локальные инциденты — "+service.Label, 1080, 670, user.FullName)
    {
        _service=service; _user=user;
        Lbl(this,"Локальная БД: "+service.Label+". Центральное подключение не требуется.",20,74,1040,true);
        _grid=Grid(this,20,105,1040,218,"№","Дата","Тип","Описание","Статус");
        _grid.Columns[0].FillWeight=45; _grid.Columns[1].FillWeight=90; _grid.Columns[2].FillWeight=90;
        _grid.Columns[3].FillWeight=200; _grid.Columns[4].FillWeight=70;
        _grid.SelectionChanged+=(s,e)=>ShowSelected();
        Lbl(this,"Новый инцидент",20,337,500,true);
        _type=Combo(this,20,364,300,IncidentTypes.Error,IncidentTypes.Failure,IncidentTypes.Unauthorized);
        _description=Txt(this,20,402,500,"Описание проблемы",multiline:true,h:100); _description.MaxLength=2000;
        _create=Btn(this,"Зарегистрировать",20,512,220,true,Async(()=>RunAsync(CreateAsync)));
        _selected=Lbl(this,"Выберите инцидент",550,337,510,true);
        Lbl(this,"Причина",550,364,510); _cause=Txt(this,550,390,510,"Причина",multiline:true,h:65); _cause.MaxLength=2000;
        Lbl(this,"Принятые меры",550,464,510); _measures=Txt(this,550,490,510,"Принятые меры",multiline:true,h:65); _measures.MaxLength=2000;
        _save=Btn(this,"В работу / сохранить",550,565,240,false,Async(()=>RunAsync(()=>SaveAsync(false))));
        _close=Btn(this,"Закрыть инцидент",810,565,250,true,Async(()=>RunAsync(()=>SaveAsync(true))));
        Lbl(this,"Изменения синхронизируются агентом SQL Server при наличии связи. Уведомления поддержки здесь не отправляются.",20,610,1040,false,Muted,40);
        _refresh=Btn(this,"Обновить список",250,512,270,false,Async(()=>RunAsync(LoadAsync)));
        Btn(this,"Выйти",20,565,120,false,(s,e)=>Close());
        LoadOnShown(()=>RunAsync(LoadAsync));
        ShowSelected();
    }
    private OfflineIncidentService.Row Current => SelectedTag<OfflineIncidentService.Row>(_grid);
    private void ShowSelected()
    {
        if (_cause==null || _measures==null || _selected==null) return;
        var r=Current;
        _selected.Text=r==null ? "Выберите инцидент" : $"Инцидент № {r.Id} · {r.Status}";
        _cause.Text=r?.Cause??""; _measures.Text=r?.Measures??"";
        bool canEdit=r!=null && r.Status!=IncidentStatus.Closed && !_busy;
        _cause.ReadOnly=!canEdit; _measures.ReadOnly=!canEdit;
        if (_save!=null) _save.Enabled=canEdit;
        if (_close!=null) _close.Enabled=canEdit;
    }
    private async Task RunAsync(Func<Task> action)
    {
        if (_busy) return;
        _busy=true; _create.Enabled=false; _refresh.Enabled=false; _save.Enabled=false; _close.Enabled=false; _grid.Enabled=false;
        try { await action(); }
        finally
        {
            _busy=false; _grid.Enabled=true; _create.Enabled=true; _refresh.Enabled=true;
            bool edit=Current!=null && Current.Status!=IncidentStatus.Closed;
            _cause.ReadOnly=!edit; _measures.ReadOnly=!edit; _save.Enabled=edit; _close.Enabled=edit;
        }
    }
    private async Task LoadAsync()
    {
        var rows=await _service.ListAsync(_user);
        _grid.Rows.Clear();
        foreach(var r in rows) AddRow(_grid,r,r.Id,r.Created.ToString("dd.MM HH:mm"),r.Type,r.Description,r.Status);
        ShowSelected();
    }
    private async Task CreateAsync()
    {
        int id=await _service.CreateAsync(_user,(string)_type.SelectedItem,_description.Text);
        _description.Clear(); await LoadAsync(); Info($"Инцидент № {id} сохранён в локальной БД.");
    }
    private async Task SaveAsync(bool close)
    {
        var r=Current ?? throw new BusinessException("Выберите инцидент.");
        if(close && !Confirm("Закрыть инцидент?")) return;
        await _service.SaveAsync(_user,r,_cause.Text,_measures.Text,close);
        await LoadAsync(); Info("Изменения сохранены в локальной БД.");
    }
}
