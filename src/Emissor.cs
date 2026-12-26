using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Security.Cryptography.Xml;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using System.Xml;

[DataContract] public class Resposta {
 [DataMember(Name="chaveAcesso")] public string Chave;
 [DataMember(Name="nfseXmlGZipB64")] public string Xml;
}
public class App : Form {
 static string Dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"EmissorNfse");
 static string Config=Path.Combine(Dir,"config.xml");
 static string Pending=Path.Combine(Dir,"pendente.txt");
 Dictionary<string,string> cfg=new Dictionary<string,string>();
 TextBox cnpj=new TextBox(), valor=new TextBox();
 const string Ns="http://www.sped.fazenda.gov.br/nfse";
 static string Dig(string s){return Regex.Replace(s??"","[^0-9]","");}
 static bool Cnpj(string s){ if(s.Length!=14 || s.Distinct().Count()==1)return false;
  int[] a={5,4,3,2,9,8,7,6,5,4,3,2}, b={6,5,4,3,2,9,8,7,6,5,4,3,2};
  for(int n=12;n<=13;n++){int sum=0;int[] w=n==12?a:b;for(int i=0;i<n;i++)sum+=(s[i]-48)*w[i];int d=sum%11;d=d<2?0:11-d;if(s[n]-48!=d)return false;}return true; }
 static void LabelAt(Control p,string t,int x,int y){p.Controls.Add(new Label{Text=t,Left=x,Top=y,AutoSize=true});}
 static Button ButtonAt(Control p,string t,int x,int y,EventHandler h){var b=new Button{Text=t,Left=x,Top=y,Width=150,Height=32};b.Click+=h;p.Controls.Add(b);return b;}
 public App(){Directory.CreateDirectory(Dir);LoadConfig();Text="Emissor NFS-e";ClientSize=new Size(490,278);StartPosition=FormStartPosition.CenterScreen;FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;
  LabelAt(this,"CNPJ do cliente",24,22);cnpj.SetBounds(24,45,430,26);Controls.Add(cnpj);
  LabelAt(this,"Valor do serviço (R$)",24,83);valor.SetBounds(24,106,430,26);Controls.Add(valor);
  ButtonAt(this,"Configurações",24,148,delegate{Settings();});ButtonAt(this,"Emitir nota",304,148,delegate{Emit();});
  ButtonAt(this,"Abrir arquivos",24,192,delegate{System.Diagnostics.Process.Start(Dir);});
  ButtonAt(this,"Resolver pendência",304,192,delegate{ResolvePending();});
  LabelAt(this,"Configure os dados fiscais antes de emitir.",24,240);
 }
 void LoadConfig(){if(!File.Exists(Config))return;var d=new XmlDocument();d.Load(Config);foreach(XmlNode n in d.DocumentElement.ChildNodes)cfg[n.Name]=n.InnerText;}
 string V(string k){return cfg.ContainsKey(k)?cfg[k]:"";}
 void Settings(){var f=new Form{Text="Configuração fiscal",ClientSize=new Size(520,570),StartPosition=FormStartPosition.CenterParent,AutoScroll=true};
  string[] keys={"Prestador","MunicipioIBGE","CodigoServico","Descricao","Serie","Simples","ApuracaoSN","RegimeEspecial","TribISS","RetISS","TotalFed","TotalEst","TotalMun","Ambiente","CertThumb","TotalSN"};
  string[] labels={"CNPJ do prestador","Código IBGE do município","Código nacional do serviço (6 dígitos)","Descrição do serviço","Série DPS reservada para este app","Simples (1 não, 2 MEI, 3 ME/EPP)","Apuração SN (1, 2 ou 3, quando aplicável)","Regime especial (0 se nenhum)","Tributação ISS (1 tributável)","Retenção ISS (1 não, 2 tomador, 3 intermediário)","Tributos federais estimados (%)","Tributos estaduais estimados (%)","Tributos municipais estimados (%)","Ambiente (2 teste, 1 produção)","Impressão digital do certificado","Alíquota nominal SN (%) para ME/EPP"};
  var boxes=new Dictionary<string,TextBox>();int y=12;foreach(string k in keys){LabelAt(f,labels[Array.IndexOf(keys,k)],12,y+4);var b=new TextBox{Left=292,Top=y,Width=210,Text=V(k)};f.Controls.Add(b);boxes[k]=b;y+=31;}
  ButtonAt(f,"Selecionar certificado",12,y,delegate{try{var c=SelectCert();if(c!=null)boxes["CertThumb"].Text=c.Thumbprint;}catch(Exception e){Error(e);}});
  ButtonAt(f,"Salvar",350,y,delegate{try{var next=new Dictionary<string,string>();foreach(var k in keys)next[k]=boxes[k].Text.Trim();Validate(next);var d=new XmlDocument();var root=d.CreateElement("config");d.AppendChild(root);foreach(var k in keys){var n=d.CreateElement(k);n.InnerText=next[k];root.AppendChild(n);}d.Save(Config);cfg=next;f.Close();}catch(Exception e){Error(e);}});f.ShowDialog(this);
 }
 static void Validate(Dictionary<string,string> c){Func<string,string> v=k=>c.ContainsKey(k)?c[k]:"";
  if(!Cnpj(Dig(v("Prestador"))) || !Regex.IsMatch(v("MunicipioIBGE"),"^[0-9]{7}$") || !Regex.IsMatch(v("CodigoServico"),"^[0-9]{6}$") || String.IsNullOrWhiteSpace(v("Descricao")) || !Regex.IsMatch(v("Serie"),"^[0-9]{1,5}$") || !Regex.IsMatch(v("Simples"),"^[123]$") || !Regex.IsMatch(v("RegimeEspecial"),"^[0-9]$") || !Regex.IsMatch(v("TribISS"),"^[1-4]$") || !Regex.IsMatch(v("RetISS"),"^[123]$") || !Regex.IsMatch(v("Ambiente"),"^[12]$") || String.IsNullOrWhiteSpace(v("CertThumb")))throw new Exception("Confira os campos fiscais e o certificado.");
  if(v("Simples")=="3" && !Regex.IsMatch(v("ApuracaoSN"),"^[123]$"))throw new Exception("Informe a apuração do Simples.");
  if(v("Simples")=="1")foreach(var k in new[]{"TotalFed","TotalEst","TotalMun"})if(Money(v(k),true)>100)throw new Exception("Percentual de tributos inválido.");
  if(v("Simples")=="3" && Money(v("TotalSN"),true)>100)throw new Exception("Alíquota do Simples inválida.");
 }
 static decimal Money(string s,bool zero){decimal d;if(!decimal.TryParse(s.Replace(',','.'),NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out d)||d<0||(!zero&&d==0)||Decimal.Round(d,2)!=d)throw new Exception("Valor inválido. Use até duas casas decimais, sem separador de milhar.");return d;}
 static X509Certificate2 SelectCert(){using(var s=new X509Store(StoreName.My,StoreLocation.CurrentUser)){s.Open(OpenFlags.ReadOnly);var cs=new X509Certificate2Collection();foreach(X509Certificate2 c in s.Certificates)if(c.HasPrivateKey && DateTime.Now>=c.NotBefore && DateTime.Now<=c.NotAfter)cs.Add(c);var sel=X509Certificate2UI.SelectFromCollection(cs,"Certificado A1","Selecione o certificado do prestador",X509SelectionFlag.SingleSelection);return sel.Count==0?null:sel[0];}}
 X509Certificate2 Cert(){using(var s=new X509Store(StoreName.My,StoreLocation.CurrentUser)){s.Open(OpenFlags.ReadOnly);var cs=s.Certificates.Find(X509FindType.FindByThumbprint,V("CertThumb").Replace(" ",""),false);if(cs.Count==0||!cs[0].HasPrivateKey||DateTime.Now<cs[0].NotBefore||DateTime.Now>cs[0].NotAfter)throw new Exception("Certificado indisponível ou vencido.");return cs[0];}}
 static void Add(XmlDocument d,XmlNode p,string name,string value){var n=d.CreateElement(name,Ns);n.InnerText=value;p.AppendChild(n);}
 static XmlElement Group(XmlDocument d,XmlNode p,string name){var n=d.CreateElement(name,Ns);p.AppendChild(n);return n;}
 static string Dec(decimal d){return d.ToString("0.00",CultureInfo.InvariantCulture);}
 XmlDocument Build(string client,decimal amount,long number){var d=new XmlDocument();d.PreserveWhitespace=false;d.AppendChild(d.CreateXmlDeclaration("1.0","UTF-8",null));var root=d.CreateElement("DPS",Ns);root.SetAttribute("versao","1.01");d.AppendChild(root);var inf=Group(d,root,"infDPS");string serie=V("Serie"), prest=Dig(V("Prestador"));inf.SetAttribute("Id","DPS"+V("MunicipioIBGE")+"2"+prest+Int32.Parse(serie).ToString("D5")+number.ToString("D15"));
  DateTimeOffset now=DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(-3));Action<string,string> a=(k,v)=>Add(d,inf,k,v);
  a("tpAmb",V("Ambiente"));a("dhEmi",now.ToString("yyyy-MM-ddTHH:mm:sszzz"));a("verAplic","EmissorWindows_1.0");a("serie",Int32.Parse(serie).ToString());a("nDPS",number.ToString());a("dCompet",now.ToString("yyyy-MM-dd"));a("tpEmit","1");a("cLocEmi",V("MunicipioIBGE"));
  var p=Group(d,inf,"prest");Add(d,p,"CNPJ",prest);var rt=Group(d,p,"regTrib");Add(d,rt,"opSimpNac",V("Simples"));if(V("Simples")=="3")Add(d,rt,"regApTribSN",V("ApuracaoSN"));Add(d,rt,"regEspTrib",V("RegimeEspecial"));
  var t=Group(d,inf,"toma");Add(d,t,"CNPJ",client);var s=Group(d,inf,"serv");var loc=Group(d,s,"locPrest");Add(d,loc,"cLocPrestacao",V("MunicipioIBGE"));var sv=Group(d,s,"cServ");Add(d,sv,"cTribNac",V("CodigoServico"));Add(d,sv,"xDescServ",V("Descricao"));
  var vals=Group(d,inf,"valores");var vp=Group(d,vals,"vServPrest");Add(d,vp,"vServ",Dec(amount));var tr=Group(d,vals,"trib");var tm=Group(d,tr,"tribMun");Add(d,tm,"tribISSQN",V("TribISS"));Add(d,tm,"tpRetISSQN",V("RetISS"));var tt=Group(d,tr,"totTrib");
  if(V("Simples")=="3")Add(d,tt,"pTotTribSN",Dec(Money(V("TotalSN"),true)));
  else if(V("Simples")=="2")Add(d,tt,"indTotTrib","0");
  else {var pt=Group(d,tt,"pTotTrib");Add(d,pt,"pTotTribFed",Dec(Money(V("TotalFed"),true)));Add(d,pt,"pTotTribEst",Dec(Money(V("TotalEst"),true)));Add(d,pt,"pTotTribMun",Dec(Money(V("TotalMun"),true)));}
  return d;
 }
 static void Sign(XmlDocument d,X509Certificate2 cert){var sx=new SignedXml(d);sx.SigningKey=cert.GetRSAPrivateKey();sx.SignedInfo.CanonicalizationMethod=SignedXml.XmlDsigC14NTransformUrl;sx.SignedInfo.SignatureMethod="http://www.w3.org/2001/04/xmldsig-more#rsa-sha256";var r=new Reference("#"+((XmlElement)d.DocumentElement.FirstChild).GetAttribute("Id"));r.DigestMethod="http://www.w3.org/2001/04/xmlenc#sha256";r.AddTransform(new XmlDsigEnvelopedSignatureTransform());r.AddTransform(new XmlDsigC14NTransform());sx.AddReference(r);var ki=new KeyInfo();ki.AddClause(new KeyInfoX509Data(cert));sx.KeyInfo=ki;sx.ComputeSignature();d.DocumentElement.AppendChild(d.ImportNode(sx.GetXml(),true));}
 static string Zip(string s){byte[] b=Encoding.UTF8.GetBytes(s);using(var m=new MemoryStream()){using(var g=new GZipStream(m,CompressionMode.Compress,true))g.Write(b,0,b.Length);return Convert.ToBase64String(m.ToArray());}}
 static string Unzip(string s){using(var m=new MemoryStream(Convert.FromBase64String(s)))using(var g=new GZipStream(m,CompressionMode.Decompress))using(var r=new StreamReader(g,Encoding.UTF8))return r.ReadToEnd();}
 void ResolvePending(){if(!File.Exists(Pending)){MessageBox.Show(this,"Nenhuma pendência.");return;}string p=File.ReadAllText(Pending);if(MessageBox.Show(this,"A emissão pode ter sido autorizada. Consulte a DPS no Emissor Nacional e salve o XML, se houver. Só prossiga após confirmar a situação.\n\nRegistro: "+p+"\n\nConfirmou e resolveu a pendência?","Reconciliação manual",MessageBoxButtons.YesNo,MessageBoxIcon.Warning)==DialogResult.Yes)File.Delete(Pending);}
 void Emit(){try{if(File.Exists(Pending))throw new Exception("Existe uma emissão pendente. Consulte a situação antes de emitir novamente. Use Resolver pendência.");Validate(cfg);string client=Dig(cnpj.Text);if(!Cnpj(client))throw new Exception("CNPJ do cliente inválido.");decimal amount=Money(valor.Text,false);var cert=Cert();string env=V("Ambiente")=="1"?"PRODUÇÃO (nota válida)":"TESTE (sem validade fiscal)";
  if(MessageBox.Show(this,"Emitir em "+env+"?\nCNPJ: "+client+"\nValor: R$ "+Dec(amount),"Confirmar emissão",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
  string seq=Path.Combine(Dir,"sequencia-"+V("Ambiente")+"-"+Dig(V("Prestador"))+"-"+V("Serie")+".txt");long number=File.Exists(seq)?Int64.Parse(File.ReadAllText(seq))+1:1;File.WriteAllText(seq,number.ToString());var d=Build(client,amount,number);Sign(d,cert);
  string folder=Path.Combine(Dir,"dps-"+V("Ambiente")+"-"+Dig(V("Prestador"))+"-"+V("Serie")+"-"+number);Directory.CreateDirectory(folder);File.WriteAllText(Path.Combine(folder,"dps-assinada.xml"),d.OuterXml,new UTF8Encoding(false));
  string url=V("Ambiente")=="1"?"https://sefin.nfse.gov.br/SefinNacional/nfse":"https://sefin.producaorestrita.nfse.gov.br/SefinNacional/nfse";
  File.WriteAllText(Pending,((XmlElement)d.DocumentElement.FirstChild).GetAttribute("Id")+" | "+folder);
  ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;var req=(HttpWebRequest)WebRequest.Create(url);req.Method="POST";req.ContentType="application/json";req.Accept="application/json";req.ClientCertificates.Add(cert);req.Timeout=60000;
  byte[] body=Encoding.UTF8.GetBytes("{\"dpsXmlGZipB64\":\""+Zip(d.OuterXml)+"\"}");req.ContentLength=body.Length;using(var stream=req.GetRequestStream())stream.Write(body,0,body.Length);
  string json;using(var resp=req.GetResponse())using(var rd=new StreamReader(resp.GetResponseStream()))json=rd.ReadToEnd();File.WriteAllText(Path.Combine(folder,"resposta.json"),json);
  Resposta result;using(var m=new MemoryStream(Encoding.UTF8.GetBytes(json)))result=(Resposta)new DataContractJsonSerializer(typeof(Resposta)).ReadObject(m);
  if(result==null||String.IsNullOrEmpty(result.Xml))throw new Exception("Resposta sem XML autorizado. Consulte a DPS antes de repetir. Arquivos: "+folder);
  string xml=Unzip(result.Xml);File.WriteAllText(Path.Combine(folder,"nfse.xml"),xml,new UTF8Encoding(false));string pdf=Path.Combine(folder,"nfse.pdf");Pdf(pdf,xml,client,amount,result.Chave);File.Delete(Pending);MessageBox.Show(this,"Nota salva em:\n"+folder);System.Diagnostics.Process.Start(pdf);
 }catch(WebException e){string detail=e.Message;if(e.Response!=null)using(var r=new StreamReader(e.Response.GetResponseStream()))detail=r.ReadToEnd();MessageBox.Show(this,"Falha na comunicação. Consulte a situação da DPS antes de repetir.\n"+detail,"Emissão",MessageBoxButtons.OK,MessageBoxIcon.Warning);}catch(Exception e){Error(e);}}
 static void Pdf(string path,string xml,string client,decimal amount,string key){var d=new XmlDocument();d.XmlResolver=null;d.LoadXml(xml);var n=d.SelectSingleNode("//*[local-name()='nNFSe']");string num=n==null?"":n.InnerText;
  string[] lines={"NFS-e - Representação auxiliar","Número: "+num,"Prestador: "+VStatic(d,"prest","CNPJ"),"Tomador: "+client,"Valor do serviço: R$ "+Dec(amount),"Chave: "+key,"Serviço: "+VStatic(d,"cServ","xDescServ"),"O XML autorizado é o documento fiscal oficial."};
  var content=new StringBuilder("BT /F1 12 Tf 45 790 Td 18 TL\n");foreach(string line in lines){byte[] bytes=Encoding.GetEncoding(1252).GetBytes(line);content.Append("<").Append(BitConverter.ToString(bytes).Replace("-","")).Append("> Tj T*\n");}content.Append("ET");string stream=content.ToString();var objs=new[]{"<< /Type /Catalog /Pages 2 0 R >>","<< /Type /Pages /Kids [3 0 R] /Count 1 >>","<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 4 0 R >> >> /Contents 5 0 R >>","<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>","<< /Length "+Encoding.ASCII.GetByteCount(stream)+" >>\nstream\n"+stream+"\nendstream"};using(var f=File.Create(path)){var offsets=new List<long>();Action<string> write=t=>{byte[] b=Encoding.ASCII.GetBytes(t);f.Write(b,0,b.Length);};write("%PDF-1.4\n");for(int i=0;i<objs.Length;i++){offsets.Add(f.Position);write((i+1)+" 0 obj\n"+objs[i]+"\nendobj\n");}long x=f.Position;write("xref\n0 6\n0000000000 65535 f \n");foreach(long o in offsets)write(o.ToString("D10")+" 00000 n \n");write("trailer\n<< /Size 6 /Root 1 0 R >>\nstartxref\n"+x+"\n%%EOF");}}
 static string VStatic(XmlDocument d,string group,string field){var n=d.SelectSingleNode("//*[local-name()='"+group+"']/*[local-name()='"+field+"']");return n==null?"":n.InnerText;}
 void Error(Exception e){MessageBox.Show(this,e.Message,"Emissor NFS-e",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
 [STAThread] public static void Main(){bool created;using(var mutex=new System.Threading.Mutex(true,@"Local\EmissorNfseDesktop",out created)){if(!created){MessageBox.Show("O emissor já está aberto.");return;}Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);Application.Run(new App());}}
}
