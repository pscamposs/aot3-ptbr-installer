using System;
using System.Linq;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using System.Security.Cryptography;
class Teste {
    static string Hash(string path){using(var f=File.OpenRead(path))using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(f)).Replace("-","").ToLowerInvariant();}
    static void Assert(bool ok){if(!ok)throw new Exception("Falha de validação");}
    static void Reject(Action fn){try{fn();}catch(InvalidDataException){return;}throw new Exception("Não bloqueou");}
    [STAThread] public static int Main(){
        string root=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"AOT3-"+Guid.NewGuid().ToString("N"))).FullName;
        var app=new Application();
        app.Dispatcher.BeginInvoke(new Action(async delegate{
            try{
                var folder=Directory.CreateDirectory(Path.Combine(root,"asset","archive")).FullName;
                File.WriteAllText(Path.Combine(root,"AOT3.exe"),"");
                foreach(var n in Motor.Names)File.Copy(Path.Combine("..","originais",n),Path.Combine(folder,n));
                var s=Motor.Inspect(root);Assert(s.CanApply&&!s.CanRestore);
                Action<int,string> cb=(v,t)=>Console.WriteLine(t);
                Motor.Playing=true;
                Reject(()=>Motor.Run(root,false,cb));
                Motor.Playing=false;
                Motor.Fail=true;
                try{Motor.Run(root,false,cb);throw new Exception("Simulação");}catch(IOException e){Assert(e.Message=="teste");}
                Motor.Fail=false;Assert(s.Files.Select(Hash).SequenceEqual(Motor.Clean));
                Console.WriteLine("Rollback OK");
                await new Tela().Preview(root,"build/instalar-");
                Assert(s.Files.Select(Hash).SequenceEqual(Motor.Target));
                Assert(s.Backup.Select(Hash).SequenceEqual(Motor.Clean));
                File.AppendAllText(s.Files[0],"x");
                Reject(()=>Motor.Run(root,true,cb));
                File.WriteAllLines(s.Info,new[]{"0.9.0",Hash(s.Files[0]),Hash(s.Files[1])});
                Assert(Motor.Inspect(root).CanApply);
                Motor.Run(root,false,cb);
                Assert(s.Files.Select(Hash).SequenceEqual(Motor.Target));
                File.WriteAllLines(s.Info,new[]{"9.0.0",Hash(s.Files[0]),Hash(s.Files[1])});
                Reject(()=>Motor.Run(root,false,cb));
                File.WriteAllLines(s.Info,new[]{Release.Number,Hash(s.Files[0]),Hash(s.Files[1])});
                File.AppendAllText(s.Backup[0],"z");
                Reject(()=>Motor.Run(root,true,cb));
                File.Copy(Path.Combine("..","originais",Motor.Names[0]),s.Backup[0],true);
                await new Tela().Preview(root,"build/remover-");
                Assert(s.Files.Select(Hash).SequenceEqual(Motor.Clean));
                Assert(s.Backup.Select(Hash).SequenceEqual(Motor.Clean));
                Console.WriteLine("OK");app.Shutdown(0);
            }catch(Exception e){Console.WriteLine(e);app.Shutdown(1);}
            finally{if(Path.GetDirectoryName(root)==Path.GetTempPath().TrimEnd('\\')&&Path.GetFileName(root).StartsWith("AOT3-"))Directory.Delete(root,true);}
        }));
        return app.Run();
    }
}
