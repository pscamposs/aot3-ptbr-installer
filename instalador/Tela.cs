using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Markup;
using System.Windows.Input;
using System.Windows.Threading;
using Microsoft.Win32;
using Path=System.IO.Path;

class Tela:Window{
    Grid grid;
    Button action,pick,back;
    TextBox folder;
    TextBlock status,hint,heading;
    ProgressBar progress;
    DispatcherTimer timer=new DispatcherTimer();
    Motor.State state;
    int sequence;
    bool busy,confirm,complete;
    T Get<T>(string name)where T:class{return (T)grid.FindName(name);}
    public Tela(){
        Title="Attack on Titan 3   •   Tradução PT-BR";
        WindowStartupLocation=WindowStartupLocation.CenterScreen;
        ResizeMode=ResizeMode.CanMinimize;
        SizeToContent=SizeToContent.Height;
        FontFamily=new FontFamily("Segoe UI");
        Background=new SolidColorBrush(Color.FromRgb(24,25,25));
        Width=Math.Min(768,SystemParameters.WorkArea.Width-8);
        MaxHeight=SystemParameters.WorkArea.Height;
        using(var stream=Motor.Resource("Tela.xaml"))grid=(Grid)XamlReader.Load(stream);
        Content=new ScrollViewer{Content=grid,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
        using(var stream=Motor.Resource("muralha.png")){
            Get<Image>("Art").Source=BitmapFrame.Create(stream,BitmapCreateOptions.None,BitmapCacheOption.OnLoad);
        }
        Get<TextBlock>("Version").Text="Edição da comunidade   /   v"+Release.Number;
        action=Get<Button>("Action");back=Get<Button>("Back");pick=Get<Button>("Pick");
        folder=Get<TextBox>("Folder");status=Get<TextBlock>("Status");
        hint=Get<TextBlock>("Hint");heading=Get<TextBlock>("HintTitle");
        progress=Get<ProgressBar>("Progress");
        Layout(Width);
        timer.Interval=TimeSpan.FromMilliseconds(400);
        timer.Tick+=async delegate{timer.Stop();await Inspect();};
        folder.TextChanged+=delegate{Reset();timer.Stop();timer.Start();};
        pick.Click+=delegate{
            var d=new OpenFileDialog{Filter="Executável do jogo|AOT3.exe",Title="Selecione AOT3.exe na pasta do jogo",CheckFileExists=true};
            if(d.ShowDialog(this)==true)folder.Text=Path.GetDirectoryName(d.FileName);
        };
        back.Click+=delegate{if(confirm)ShowState(state);else if(state!=null&&state.CanApply&&state.CanRestore)Ask();else Close();};
        action.Click+=async delegate{await Act();};
        Closing+=(o,e)=>{e.Cancel=busy;};
        PreviewKeyDown+=(o,e)=>{if(e.Key==Key.Escape&&!busy){if(confirm)ShowState(state);else Close();e.Handled=true;}};
        Loaded+=delegate{folder.Text=Detect();if(folder.Text.Length==0)Reset();};
    }
    void Layout(double w){
        bool compact=w<560;
        Get<Grid>("Hero").Height=compact?152:Math.Max(222,w*0.28);
        var shade=(LinearGradientBrush)Get<System.Windows.Shapes.Rectangle>("Shade").Fill.Clone();
        shade.GradientStops[1].Offset=compact?.56:.34;
        shade.GradientStops[2].Offset=compact?.89:.65;
        Get<System.Windows.Shapes.Rectangle>("Shade").Fill=shade;
        Get<TextBlock>("Title").FontSize=compact?30:46;
        Get<StackPanel>("Body").Margin=new Thickness(compact?16:32,22,compact?16:32,22);
        if(compact){action.Padding=back.Padding=new Thickness(10,0,10,0);action.FontSize=back.FontSize=13;}
    }
    static string Detect(){
        var dir=new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
        for(int i=0;i<4&&dir!=null;i++,dir=dir.Parent)
            if(File.Exists(Path.Combine(dir.FullName,"AOT3.exe")))return dir.FullName;
        string steam=Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamPath","") as string;
        if(!String.IsNullOrEmpty(steam)){
            string common=Path.Combine(steam,"steamapps","common");
            try{
                if(Directory.Exists(common))foreach(string p in Directory.GetDirectories(common))
                    if(File.Exists(Path.Combine(p,"AOT3.exe")))return p;
            }catch(IOException){}catch(UnauthorizedAccessException){}
        }
        return "";
    }
    string Root{get{return folder.Text.Trim().Trim('"');}}
    void Message(string text,string color){
        status.Text=text;
        status.Foreground=(Brush)new BrushConverter().ConvertFromString(color);
    }
    void Reset(){
        sequence++;state=null;complete=confirm=false;
        action.Content="_Instalar tradução";action.IsEnabled=false;
        back.Content="_Fechar";progress.Visibility=Visibility.Collapsed;
        heading.Text="Backup automático";
        hint.Text="Os originais serão salvos antes da instalação. Para restaurá-los, abra este instalador novamente.";
        Message(Root.Length==0?"Aguardando seleção da pasta.":"Verificando compatibilidade…","#CFC8BD");
    }
    void ShowState(Motor.State info){
        Reset();state=info;
        Message(info.Label,"#A5DFB2");
        if(info.CanRestore){
            heading.Text="Backup verificado";
            hint.Text=info.CanApply?"A atualização usa o backup original. Você também pode restaurar o jogo.":"Use o idioma English no jogo para ver os textos em português. A desinstalação restaura os arquivos originais.";
            action.Content=info.CanApply?"_Atualizar tradução":"_Desinstalar";
            if(info.CanApply)back.Content="_Restaurar";
        }
        action.IsEnabled=true;
    }
    async Task Inspect(){
        string path=Root;int id=sequence;
        if(path.Length==0)return;
        try{
            var result=await Task.Run(()=>Motor.Inspect(path));
            if(sequence==id)ShowState(result);
        }catch(Exception ex){if(sequence==id)Message(ex.GetBaseException().Message,"#FFAB91");}
    }
    void Ask(){
        confirm=true;heading.Text="Desinstalar a tradução?";
        hint.Text="Os dois arquivos originais serão restaurados. O backup e os jogos salvos serão mantidos.";
        action.Content="_Confirmar remoção";back.Content="_Cancelar";back.Focus();
    }
    async Task Act(){
        if(busy)return;
        if(complete){Close();return;}
        if(state==null){await Inspect();return;}
        if(!state.CanApply&&!confirm){Ask();return;}
        string path=Root;
        bool restore=confirm;
        busy=true;action.IsEnabled=back.IsEnabled=pick.IsEnabled=folder.IsEnabled=false;
        progress.Value=0;progress.Visibility=Visibility.Visible;
        try{
            await Task.Run(()=>Motor.Run(path,restore,(v,t)=>Dispatcher.Invoke(new Action(()=>{progress.Value=v;Message(t,"#EBE6DC");}))));
            complete=true;confirm=false;
            heading.Text=restore?"Jogo restaurado":"Tudo pronto";
            hint.Text=restore?"A tradução foi removida. O backup foi mantido para uso futuro.":"Abra o jogo e selecione English para jogar em português do Brasil.";
            Message(status.Text,"#A5DFB2");
            back.Visibility=Visibility.Collapsed;action.Content="_Concluir";
        }catch(Exception ex){
            Reset();Message(ex.GetBaseException().Message,"#FFAB91");action.Content="_Verificar de novo";
        }finally{
            busy=false;action.IsEnabled=back.IsEnabled=true;pick.IsEnabled=folder.IsEnabled=!complete;
        }
    }
#if TEST
    public async Task Preview(string path,string output){
        timer.Stop();folder.Text=path;timer.Stop();await Inspect();
        foreach(int w in new[]{375,768,1440}){
            Layout(w);
            grid.Measure(new Size(w,double.PositiveInfinity));
            grid.Arrange(new Rect(0,0,w,grid.DesiredSize.Height));grid.UpdateLayout();
            var bmp=new RenderTargetBitmap(w,(int)Math.Ceiling(grid.ActualHeight),96,96,PixelFormats.Pbgra32);
            bmp.Render(grid);var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(bmp));
            using(var file=File.Create(output+w+".png"))enc.Save(file);
        }
        if(state==null)throw new Exception(status.Text);
        if(state.CanRestore){await Act();if(!confirm)throw new Exception("Confirmação");ShowState(state);await Act();}
        await Act();if(!complete)throw new Exception(status.Text);
    }
#endif
    [STAThread] public static void Main(){
        var app=new Application();app.Run(new Tela());
    }
}

