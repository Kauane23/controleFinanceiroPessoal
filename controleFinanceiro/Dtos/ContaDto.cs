using System.ComponentModel.DataAnnotations;

namespace controleFinanceiro.Dtos
{
    // O saldo não é informado no cadastro: ele começa em 0
    // e é atualizado automaticamente pelas movimentações.
    public class ContaDto
    {
        [StringLength(100)]
        public string? Nome { get; set; }

        [StringLength(150)]
        public string? NomeInstituicao { get; set; }

        [Required(ErrorMessage = "O tipo da conta é obrigatório.")]
        [StringLength(100)]
        public string Tipo { get; set; } = string.Empty;

        [Range(1, int.MaxValue, ErrorMessage = "Informe um usuário válido.")]
        public int UsuarioId { get; set; }
    }
}