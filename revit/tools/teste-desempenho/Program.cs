using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using MetroSP.Ifc;

// Etapas do complemento do IFC na ordem do ExportarIfcCommand, com o Revit simulado (respostas fixas).
string entrada = args.Length > 0 ? args[0] : throw new ArgumentException("informe o .ifc");
string saida = args.Length > 1 ? args[1] : Path.Combine(Path.GetTempPath(), "teste-desempenho.ifc");
var relogio = Stopwatch.StartNew();
TimeSpan ultimo = TimeSpan.Zero;
void Marca(string etapa)
{
    Console.WriteLine($"{etapa,-34} {(relogio.Elapsed - ultimo).TotalSeconds,7:0.00} s");
    ultimo = relogio.Elapsed;
}

var proxies = CorrecoesIfc.TagsDeProxies(entrada);
Marca("proxies (leitura do arquivo)");
var m = StepModel.Load(entrada);
Marca("carregar o IFC");
int grids = m.OfType("IFCGRID").Count();
var perfis = PerfisIfc.Aplicar(m, id => new PerfilRevit { Comprimento = 1 });
Marca("perfis");
var conf = ConferenciaGeometriaIfc.Aplicar(m, id => new ConferenciaGeometriaIfc.CaixaRevit { Min = new double[3], Max = new double[3] });
Marca("conferência das medidas");
var (status, estado) = StatusFaseIfc.Aplicar(m, id => "NEW", new HashSet<string>(), _ => { });
Marca("status de fase");
var barras = new Dictionary<long, IReadOnlyList<BarraRevit>>();
IReadOnlyList<BarraRevit> Barras(long id) => new List<BarraRevit> { new BarraRevit { Comprimento = 2, Peso = 3 } };
var arm = ArmaduraIfc.Aplicar(m, Barras);
Marca("armaduras (Qto)");
var cor = CorrecoesIfc.Aplicar(m, new FonteRevit
{
    Quantidades = (id, p, c) => null,
    ClassesPedidas = new Dictionary<long, string>(),
    TipoValido = (c, t) => false,
    Tela = id => null,
    Sistemas = id => null,
    Materiais = id => null,
});
Marca("correções do exportador");
var iso = ArmaduraIsoIfc.Aplicar(m, id => null, Barras);
Marca("armaduras (dados padrão)");
int tipadas = TiposMetroIfc.Aplicar(m);
Marca("tipos dos Psets do Metrô");
m.Save(saida);
Marca("gravar o IFC");
Console.WriteLine($"{"total",-34} {relogio.Elapsed.TotalSeconds,7:0.00} s");
Console.WriteLine($"proxies {proxies.Count}, grids {grids}, perfis {perfis.Extrusoes}/{perfis.Encurtados}, medidas {conf.Conferidos}/{conf.SemCaixa}/{conf.Divergencias.Count}, " +
                  $"status {status}/{estado}, armaduras {arm.Gravadas}, correções {cor.Alterou}, iso {iso.Alterou}, tipadas {tipadas}");
