using System.ComponentModel.DataAnnotations;

namespace controleFinanceiro.Dtos
{
    public class CategoriaDto
    {
        [Required(ErrorMessage = "O nome da categoria é obrigatório.")]
        [StringLength(100)]
        public string Nome { get; set; } = string.Empty;
    }
}