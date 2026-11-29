using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.IO;
using System.Linq;

namespace Hydra.Kernel
{
    public sealed class RecipeIngredientItem
    {
        public string Nome { get; set; }
        public double QuantidadeNecessaria { get; set; }
        public double FatorDesperdicioPct { get; set; }
        public string Unidade { get; set; }
        public string LojaPreferencial { get; set; } = "Pingo Doce Reboleira";
    }

    public sealed class CulinaryRecipe
    {
        public string Codigo { get; set; }
        public string Titulo { get; set; }
        public string Categoria { get; set; }
        public int Doses { get; set; }
        public List<RecipeIngredientItem> Ingredientes { get; } = new List<RecipeIngredientItem>();
    }

    public sealed class ShoppingShortageItem
    {
        public string Ingrediente { get; set; }
        public double QuantidadeEmFalta { get; set; }
        public string Unidade { get; set; }
        public string LojaSugerida { get; set; }
    }

    public sealed class KeelixMealProposal
    {
        public CulinaryRecipe ReceitaEscolhida { get; set; }
        public List<ShoppingShortageItem> ListaReposicao { get; } = new List<ShoppingShortageItem>();
        public bool TudoEmStock => ListaReposicao.Count == 0;
        public string ResumoKeelix { get; set; }
        public string RotaSugerida { get; set; }
    }

    public sealed class PantryKeelixDriver
    {
        private readonly string _sqlitePath;
        private readonly Random _rng = new Random();
        private readonly List<CulinaryRecipe> _builtinBook;

        public PantryKeelixDriver(string activeDataDir)
        {
            _sqlitePath = Path.Combine(activeDataDir, "sistema.sqlite");
            _builtinBook = BuildDefaultRecipeBook();
        }

        public KeelixMealProposal SuggestRandomMealAndCheckPantry(string origemLocal = "2720 Amadora")
        {
            CulinaryRecipe chosen = _builtinBook[_rng.Next(_builtinBook.Count)];
            var proposal = new KeelixMealProposal { ReceitaEscolhida = chosen };

            Dictionary<string, double> stockAtual = ReadPantryStockFromSqlite();

            foreach (var ing in chosen.Ingredientes)
            {
                double qtdBruta = Math.Round(ing.QuantidadeNecessaria * (1.0 + (ing.FatorDesperdicioPct / 100.0)), 3);
                stockAtual.TryGetValue(ing.Nome.ToLowerInvariant(), out double emStock);

                if (emStock < qtdBruta)
                {
                    proposal.ListaReposicao.Add(new ShoppingShortageItem
                    {
                        Ingrediente = ing.Nome,
                        QuantidadeEmFalta = Math.Round(qtdBruta - emStock, 3),
                        Unidade = ing.Unidade,
                        LojaSugerida = ing.LojaPreferencial
                    });
                }
            }

            if (proposal.TudoEmStock)
            {
                proposal.ResumoKeelix = $"Sugestão Keelix: '{chosen.Titulo}' ({chosen.Doses} doses). Tens todos os ingredientes na despensa!";
                proposal.RotaSugerida = "Sem deslocação necessária — despensa completa.";
            }
            else
            {
                var lojas = proposal.ListaReposicao.Select(x => x.LojaSugerida).Distinct().ToList();
                proposal.ResumoKeelix = $"Sugestão Keelix: '{chosen.Titulo}' ({chosen.Doses} doses). Faltam {proposal.ListaReposicao.Count} item(ns) na despensa.";
                proposal.RotaSugerida = $"Rota sugerida: {origemLocal} -> {string.Join(" -> ", lojas)}";
            }

            return proposal;
        }

        private Dictionary<string, double> ReadPantryStockFromSqlite()
        {
            var stock = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
            if (!File.Exists(_sqlitePath)) return stock;

            try
            {
                using (var conn = new SQLiteConnection($"Data Source={_sqlitePath};Version=3;"))
                {
                    conn.Open();
                    // Lê da tabela despensa_stock se existir (criada no módulo Alimentação)
                    string checkTable = "SELECT name FROM sqlite_master WHERE type='table' AND name='despensa_stock';";
                    using (var chk = new SQLiteCommand(checkTable, conn))
                    {
                        if (chk.ExecuteScalar() == null) return stock;
                    }

                    string sql = "SELECT nome_artigo, quantidade_atual FROM despensa_stock;";
                    using (var cmd = new SQLiteCommand(sql, conn))
                    using (var r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            string nome = r["nome_artigo"]?.ToString();
                            double qtd = r["quantidade_atual"] != DBNull.Value ? Convert.ToDouble(r["quantidade_atual"]) : 0;
                            if (!string.IsNullOrWhiteSpace(nome))
                                stock[nome.ToLowerInvariant()] = qtd;
                        }
                    }
                }
            }
            catch
            {
                // Se a tabela ainda não existir, considera stock vazio e lista todos os ingredientes
            }

            return stock;
        }

        private static List<CulinaryRecipe> BuildDefaultRecipeBook()
        {
            return new List<CulinaryRecipe>
            {
                new CulinaryRecipe
                {
                    Codigo = "REC-001",
                    Titulo = "Espetada de Mexilhões à Moda de Aveiro",
                    Categoria = "Entrada / Mar",
                    Doses = 4,
                    Ingredientes =
                    {
                        new RecipeIngredientItem { Nome = "Mexilhão fresco", QuantidadeNecessaria = 1.2, FatorDesperdicioPct = 15, Unidade = "Kg", LojaPreferencial = "Pingo Doce Reboleira" },
                        new RecipeIngredientItem { Nome = "Vinagre", QuantidadeNecessaria = 0.2, FatorDesperdicioPct = 0, Unidade = "L", LojaPreferencial = "Pingo Doce Reboleira" },
                        new RecipeIngredientItem { Nome = "Folhas de louro", QuantidadeNecessaria = 2, FatorDesperdicioPct = 0, Unidade = "un", LojaPreferencial = "Pingo Doce Reboleira" },
                        new RecipeIngredientItem { Nome = "Azeite", QuantidadeNecessaria = 0.15, FatorDesperdicioPct = 0, Unidade = "L", LojaPreferencial = "Pingo Doce Reboleira" }
                    }
                },
                new CulinaryRecipe
                {
                    Codigo = "REC-002",
                    Titulo = "Caldeirada de Enguias à Moda da Ria de Aveiro",
                    Categoria = "Prato Principal",
                    Doses = 4,
                    Ingredientes =
                    {
                        new RecipeIngredientItem { Nome = "Enguias limpas", QuantidadeNecessaria = 1.0, FatorDesperdicioPct = 12, Unidade = "Kg", LojaPreferencial = "Mercado Municipal Amadora" },
                        new RecipeIngredientItem { Nome = "Batata para cozer", QuantidadeNecessaria = 0.8, FatorDesperdicioPct = 10, Unidade = "Kg", LojaPreferencial = "Pingo Doce Reboleira" },
                        new RecipeIngredientItem { Nome = "Cebola", QuantidadeNecessaria = 0.4, FatorDesperdicioPct = 8, Unidade = "Kg", LojaPreferencial = "Pingo Doce Reboleira" },
                        new RecipeIngredientItem { Nome = "Tomate maduro", QuantidadeNecessaria = 0.5, FatorDesperdicioPct = 5, Unidade = "Kg", LojaPreferencial = "Pingo Doce Reboleira" }
                    }
                },
                new CulinaryRecipe
                {
                    Codigo = "REC-003",
                    Titulo = "Pão de Trigo Caseiro (Ficha Técnica Base)",
                    Categoria = "Acompanhamento / Padaria",
                    Doses = 4,
                    Ingredientes =
                    {
                        new RecipeIngredientItem { Nome = "Farinha de trigo T65", QuantidadeNecessaria = 0.5, FatorDesperdicioPct = 2, Unidade = "Kg", LojaPreferencial = "Pingo Doce Reboleira" },
                        new RecipeIngredientItem { Nome = "Fermento de padeiro", QuantidadeNecessaria = 0.015, FatorDesperdicioPct = 0, Unidade = "Kg", LojaPreferencial = "Pingo Doce Reboleira" }
                    }
                }
            };
        }
    }
}
