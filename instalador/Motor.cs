using System;
using System.IO;
using System.IO.Compression;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Markup;
using System.Windows.Input;
using System.Windows.Automation;
using Path=System.IO.Path;
[assembly: AssemblyTitle("Attack on Titan 3 | Tradução PT-BR")]
[assembly: AssemblyProduct("Tradução comunitária PT-BR")]
[assembly: AssemblyVersion(Release.Number)]
static class Motor {
    public static readonly string[] Names={"data1.arc","data4.arc"};
    public static readonly string[] Clean=new string[2], Target=new string[2];
    public static Stream Resource(string name){return Assembly.GetExecutingAssembly().GetManifestResourceStream(name);}
    static string Hex(byte[] b){return BitConverter.ToString(b).Replace("-","").ToLowerInvariant();}
    static string Hash(string file){using(var sha=SHA256.Create())using(var stream=File.OpenRead(file))return Hex(sha.ComputeHash(stream));}
    static void Check(bool ok,string reason){if(!ok)throw new InvalidDataException(reason);}
    static void Patch(string[] originals,string[] stage){
        using(var reader=new BinaryReader(new GZipStream(Resource("patch.gz"),CompressionMode.Decompress))){
            for(int j=0;j<2;j++){
                Clean[j]=Hex(reader.ReadBytes(32));Target[j]=Hex(reader.ReadBytes(32));
                int length=reader.ReadInt32(),count=reader.ReadInt32();
                byte[] data=null,src=null;
                if(stage!=null){
                    src=File.ReadAllBytes(originals[j]);data=new byte[length];
                    for(int x=0;x<data.Length;x++)data[x]=255;
                }
                for(int i=0;i<count;i++){
                    int offset=reader.ReadInt32(),size=reader.ReadInt32(),pos=reader.ReadInt32(),n=reader.ReadInt32();
                    bool delta=reader.ReadInt32()!=0;
                    byte[] bytes=delta?reader.ReadBytes(n):null;
                    if(stage==null)continue;
                    if(!delta)Buffer.BlockCopy(src,offset,data,pos,n);
                    else for(int x=0;x<n;x++)data[pos+x]=(byte)(src[offset+x%size]^bytes[x]);
                }
                if(stage!=null)File.WriteAllBytes(stage[j],data);
            }
        }
    }
    static Motor(){Patch(null,null);}
    public class State {
        public string[] Files,Backup,Previous;
        public string Dir,Info,Label;
        public bool CanRestore,CanApply;
    }
    static string[] Paths(string dir){return Names.Select(n=>Path.Combine(dir,n)).ToArray();}
    static void Closed(){
#if TEST
        Check(!Playing,"Feche o jogo antes de continuar.");
#else
        Check(Process.GetProcessesByName("AOT3").Length==0,"Feche o jogo antes de continuar.");
#endif
    }
    static void Safe(string path){
        if(Directory.Exists(path)||File.Exists(path))Check((File.GetAttributes(path)&FileAttributes.ReparsePoint)==0,"Link de arquivo ou pasta não permitido no destino.");
    }
    public static State Inspect(string root){
        Check(!String.IsNullOrWhiteSpace(root)&&File.Exists(Path.Combine(root,"AOT3.exe")),"Selecione a pasta que contém AOT3.exe.");
        var s=new State();
        s.Dir=Path.Combine(root,"TraducaoPTBR");
        s.Info=Path.Combine(s.Dir,"versao.txt");
        s.Files=Paths(Path.Combine(root,"asset","archive"));
        s.Backup=Paths(Path.Combine(s.Dir,"originais"));
        Safe(s.Dir);Safe(Path.GetDirectoryName(s.Backup[0]));Safe(s.Info);
        foreach(var path in s.Files.Concat(s.Backup))Safe(path);
        Check(s.Files.All(File.Exists),"Faltam arquivos na pasta asset\\archive.");
        s.Previous=s.Files.Select(Hash).ToArray();
        var info=File.Exists(s.Info)?File.ReadAllLines(s.Info):new string[0];
        Version version=null;
        bool known=info.Length==3 && Version.TryParse(info[0],out version);
        bool clean=s.Previous.SequenceEqual(Clean),current=s.Previous.SequenceEqual(Target);
        for(int i=0;i<2;i++){
            bool original=s.Previous[i]==Clean[i];
            Check(original||s.Previous[i]==Target[i]||(known&&s.Previous[i]==info[i+1]),Names[i]+" não corresponde à versão compatível. Verifique a versão do jogo e outros mods.");
            if(File.Exists(s.Backup[i]))Check(Hash(s.Backup[i])==Clean[i],"Backup inválido de "+Names[i]+". Nenhum arquivo foi alterado.");
            else if(!original){
                string legacy=Path.Combine(root,"TraducaoBR","originais",Names[i]);
                Check(File.Exists(legacy)&&Hash(legacy)==Clean[i],"Backup original de "+Names[i]+" ausente. Restaure os arquivos pelo cliente do jogo.");
                s.Backup[i]=legacy;
            }
        }
        bool newer=known&&!clean&&version>new Version(Release.Number);
        s.CanRestore=!clean;
        s.CanApply=!newer&&!current;
        s.Label=clean?"Jogo compatível":newer?"Versão mais recente já instalada":current?"Tradução instalada":known&&s.Previous.SequenceEqual(info.Skip(1))?"Atualização disponível • v"+info[0]+" instalada":"Instalação incompleta";
        return s;
    }
    public static void Run(string root,bool restore,Action<int,string> progress){
        using(var guard=new Mutex(false,@"Local\AOT3_PTBR_Installer")){
            try{Check(guard.WaitOne(0),"Outra instalação está em andamento.");}catch(AbandonedMutexException){}
            try{Change(root,restore,progress);}finally{guard.ReleaseMutex();}
        }
    }
    static void Change(string root,bool restore,Action<int,string> progress){
        Closed();progress(6,"Verificando os arquivos do jogo…");
        var s=Inspect(root);
        Check(restore?s.CanRestore:s.CanApply,"A instalação mudou. Verifique a pasta novamente.");
        Directory.CreateDirectory(Path.Combine(s.Dir,"originais"));
        var work=Directory.CreateDirectory(Path.Combine(s.Dir,Guid.NewGuid().ToString("N"))).FullName;
        string[] stage=Paths(work),undo=stage.Select(f=>f+".anterior").ToArray();
        int changed=0;
        bool keep=false;
        try{
            progress(22,"Conferindo o backup dos originais…");
            for(int i=0;i<2;i++){
                if(!File.Exists(s.Backup[i])){
                    File.Copy(s.Files[i],stage[i]);
                    Check(Hash(stage[i])==Clean[i],"O arquivo original mudou.");
                    File.Move(stage[i],s.Backup[i]);
                }
            }
            progress(45,restore?"Preparando os arquivos originais…":"Aplicando a tradução em uma cópia…");
            var expected=restore?Clean:Target;
            if(restore)for(int i=0;i<2;i++)File.Copy(s.Backup[i],stage[i]);
            else Patch(s.Backup,stage);
            Check(stage.Select(Hash).SequenceEqual(expected),"Falha na validação do patch.");
            string manifest=Path.Combine(work,"versao.txt");
            if(!restore)File.WriteAllLines(manifest,new[]{Release.Number,Target[0],Target[1]});
            progress(75,"Finalizando e verificando a integridade…");
            for(int i=0;i<2;i++){
                Closed();
                Check(Hash(s.Files[i])==s.Previous[i],"O jogo foi alterado durante a operação.");
                File.Replace(stage[i],s.Files[i],undo[i]);changed++;
#if TEST
                if(i==0 && Fail)throw new IOException("teste");
#endif
            }
            Check(s.Files.Select(Hash).SequenceEqual(expected),"Falha na verificação final.");
            if(restore)File.Delete(s.Info);
            else if(File.Exists(s.Info))File.Replace(manifest,s.Info,null);
            else File.Move(manifest,s.Info);
        }catch{
            try{for(int i=changed-1;i>=0;i--)File.Replace(undo[i],s.Files[i],null);}
            catch{keep=true;throw new IOException("Não foi possível reverter. Cópias em "+work);}
            throw;
        }finally{
            if(!keep)try{
                foreach(string p in stage.Concat(undo).Concat(new[]{Path.Combine(work,"versao.txt")}))File.Delete(p);
                Directory.Delete(work);
            }catch(IOException){}catch(UnauthorizedAccessException){}
        }
        progress(100,restore?"Arquivos originais restaurados.":"Tradução instalada com sucesso.");
    }
#if TEST
    public static bool Fail;
    public static bool Playing;
#endif
}
