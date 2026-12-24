using System;
using System.IO;
using System.Text;
using GhostBubble;

// Stored only in a build's account-specific application data. Revalidate the signed
// receipt on each load. A blank durable record represents a verified revocation.
internal sealed class SeasonReceipts
{
    readonly SeasonLibrary library;
    readonly string account,sku,path;
    readonly Func<bool> bound;
    readonly Func<string,bool> verify;
    internal SeasonReceipts(SeasonLibrary library,string account,string sku,string path,
        Func<bool> bound,Func<string,bool> verify)
    {
        this.library=library;
        this.account=account;
        this.sku=sku;
        this.path=path;
        this.bound=bound;
        this.verify=verify;
        library.Switch(account,bound);
    }

    internal bool Suspended => File.Exists(path) && new FileInfo(path).Length==0;

    internal bool Restore()
    {
        if(!bound() || !File.Exists(path)) return false;
        try
        {
            if(new FileInfo(path).Length>65536) return false;
            var receipt=File.ReadAllText(path);
            return receipt.Length>0 && verify(receipt) && bound() && library.Reconcile(account,new[]{sku});
        }
        catch(Exception) { return false; }
    }

    internal bool Grant(string receipt)
    {
        if(!bound() || string.IsNullOrWhiteSpace(receipt) || Encoding.UTF8.GetByteCount(receipt)>65536) return false;
        try { return verify(receipt) && Commit(receipt); }
        catch(Exception) { return false; }
    }

    // Only an explicit authoritative result may revoke. Never infer this from timeout or stale metadata.
    internal bool Revoke() => Commit("");

    bool Commit(string value)
    {
        if(!bound()) return false;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            if(!File.Exists(path) || File.ReadAllText(path)!=value)
            {
                var data=Encoding.UTF8.GetBytes(value);
                string temp=path+".new";
                using(var f=new FileStream(temp,FileMode.Create,FileAccess.Write,FileShare.None))
                {
                    f.Write(data,0,data.Length);
                    f.Flush(true);
                }
                if(!bound()) return false;
                if(File.Exists(path)) File.Replace(temp,path,null);
                else File.Move(temp,path);
            }
            if(!bound() || File.ReadAllText(path)!=value) return false;
            return library.Reconcile(account,value.Length==0 ? Array.Empty<string>() : new[]{sku});
        }
        catch(Exception) { return false; }
    }
}
