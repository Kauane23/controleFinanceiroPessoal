using AutoMapper;
using AutoMapper.QueryableExtensions;
using controleFinanceiro.Data;
using controleFinanceiro.Dtos;
using controleFinanceiro.Dtos.Responses;
using controleFinanceiro.Entities;
using Microsoft.EntityFrameworkCore;

namespace controleFinanceiro.Services
{
    public class MovimentacaoService(AppDbContext context, IMapper mapper)
    {
        private readonly AppDbContext _context = context;
        private readonly IMapper _mapper = mapper;

        public async Task<ICollection<MovimentacaoResponseDto>> FindAll()
        {
            return await _context.Movimentacoes
                .ProjectTo<MovimentacaoResponseDto>(_mapper.ConfigurationProvider)
                .ToListAsync();
        }

        public async Task<MovimentacaoResponseDto?> FindById(int id)
        {
            return await _context.Movimentacoes
                .ProjectTo<MovimentacaoResponseDto>(_mapper.ConfigurationProvider)
                .FirstOrDefaultAsync(x => x.Id == id);
        }

        public async Task<MovimentacaoResponseDto> Create(MovimentacaoDto data)
        {
            // Transação: ou salva a movimentação e o saldo, ou não salva nada.
            await using var transacao = await _context.Database.BeginTransactionAsync();

            var conta = await BuscarConta(data.ContaId);
            await ValidarCategoria(data.CategoriaId);

            var movimentacao = _mapper.Map<Movimentacao>(data);

            AjustarSaldo(conta, Efeito(movimentacao));

            await _context.Movimentacoes.AddAsync(movimentacao);
            await _context.SaveChangesAsync();
            await transacao.CommitAsync();

            return (await FindById(movimentacao.Id))!;
        }

        public async Task<bool> Update(int id, MovimentacaoDto data)
        {
            await using var transacao = await _context.Database.BeginTransactionAsync();

            var movimentacao = await _context.Movimentacoes
                .FirstOrDefaultAsync(x => x.Id == id);

            if (movimentacao is null)
            {
                return false;
            }

            var contaNova = await BuscarConta(data.ContaId);
            await ValidarCategoria(data.CategoriaId);

            // 1) Desfaz o efeito da movimentação antiga na conta antiga
            var contaAntiga = movimentacao.ContaId == data.ContaId
                ? contaNova
                : await _context.Contas.FirstAsync(x => x.Id == movimentacao.ContaId);

            AjustarSaldo(contaAntiga, -Efeito(movimentacao));

            // 2) Aplica os novos dados e o novo efeito na conta nova
            _mapper.Map(data, movimentacao);

            AjustarSaldo(contaNova, Efeito(movimentacao));

            await _context.SaveChangesAsync();
            await transacao.CommitAsync();

            return true;
        }

        public async Task<bool> Delete(int id)
        {
            await using var transacao = await _context.Database.BeginTransactionAsync();

            var movimentacao = await _context.Movimentacoes
                .FirstOrDefaultAsync(x => x.Id == id);

            if (movimentacao is null)
            {
                return false;
            }

            // Desfaz o efeito da movimentação no saldo da conta
            var conta = await _context.Contas
                .FirstAsync(x => x.Id == movimentacao.ContaId);

            AjustarSaldo(conta, -Efeito(movimentacao));

            _context.Movimentacoes.Remove(movimentacao);
            await _context.SaveChangesAsync();
            await transacao.CommitAsync();

            return true;
        }

        // Receita soma (+valor), Despesa subtrai (-valor)
        private static float Efeito(Movimentacao m)
        {
            return m.Tipo == "Receita" ? m.Valor : -m.Valor;
        }

        // Arredonda em 2 casas para evitar sujeira de float (ex.: 0.30000001)
        private static void AjustarSaldo(Conta conta, float delta)
        {
            conta.SaldoAtual = (float)Math.Round(conta.SaldoAtual + delta, 2);
        }

        private async Task<Conta> BuscarConta(int contaId)
        {
            var conta = await _context.Contas.FirstOrDefaultAsync(x => x.Id == contaId);

            if (conta is null)
            {
                throw new ArgumentException("Conta não encontrada.");
            }

            return conta;
        }

        private async Task ValidarCategoria(int categoriaId)
        {
            if (!await _context.Categorias.AnyAsync(x => x.Id == categoriaId))
            {
                throw new ArgumentException("Categoria não encontrada.");
            }
        }
    }
}