using controleFinanceiro.Data;
using controleFinanceiro.Dtos;
using controleFinanceiro.Dtos.Responses;
using controleFinanceiro.Entities;
using AutoMapper;
using AutoMapper.QueryableExtensions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace controleFinanceiro.Services
{
    public class UsuarioService(AppDbContext context, IMapper mapper)
    {
        private readonly AppDbContext _context = context;
        private readonly IMapper _mapper = mapper;

        public async Task<ICollection<UsuarioResponseDto>> FindAll()
        {
            return await _context.Usuarios
                .ProjectTo<UsuarioResponseDto>(_mapper.ConfigurationProvider)
                .ToListAsync();
        }

        public async Task<UsuarioResponseDto?> FindById(int id)
        {
            return await _context.Usuarios
                .ProjectTo<UsuarioResponseDto>(_mapper.ConfigurationProvider)
                .FirstOrDefaultAsync(x => x.Id == id);
        }

        // Lista as contas de um usuário (null se o usuário não existir).
        // Só é usado se o UsuarioController tiver o endpoint /usuarios/{id}/contas.
        public async Task<ICollection<ContaResponseDto>?> FindContas(int id)
        {
            if (!await _context.Usuarios.AnyAsync(x => x.Id == id))
            {
                return null;
            }

            return await _context.Contas
                .Where(x => x.UsuarioId == id)
                .ProjectTo<ContaResponseDto>(_mapper.ConfigurationProvider)
                .ToListAsync();
        }

        public async Task<UsuarioResponseDto> Create(UsuarioDto data)
        {
            await ValidarDuplicidade(data);

            var usuario = _mapper.Map<Usuario>(data);

            // No banco o telefone é NOT NULL
            usuario.Telefone ??= string.Empty;

            var passwordHasher = new PasswordHasher<Usuario>();
            usuario.Senha = passwordHasher.HashPassword(usuario, data.Senha);

            await _context.Usuarios.AddAsync(usuario);
            await _context.SaveChangesAsync();

            return _mapper.Map<UsuarioResponseDto>(usuario);
        }

        public async Task<bool> Update(int id, UsuarioDto data)
        {
            var usuario = await _context.Usuarios
                .FirstOrDefaultAsync(x => x.Id == id);

            if (usuario is null)
            {
                return false;
            }

            await ValidarDuplicidade(data, id);

            _mapper.Map(data, usuario);

            usuario.Telefone ??= string.Empty;

            var passwordHasher = new PasswordHasher<Usuario>();
            usuario.Senha = passwordHasher.HashPassword(usuario, data.Senha);

            await _context.SaveChangesAsync();

            return true;
        }

        public async Task<bool> Delete(int id)
        {
            var usuario = await _context.Usuarios
                .FirstOrDefaultAsync(x => x.Id == id);

            if (usuario is null)
            {
                return false;
            }

            if (await _context.Contas.AnyAsync(x => x.UsuarioId == id))
            {
                throw new ArgumentException(
                    "Não é possível excluir: o usuário possui contas cadastradas.");
            }

            _context.Usuarios.Remove(usuario);
            await _context.SaveChangesAsync();

            return true;
        }

        // E-mail e CPF são UNIQUE no banco. Aqui devolvemos uma mensagem clara
        // em vez de deixar estourar erro 500. No Update, ignora o próprio usuário.
        private async Task ValidarDuplicidade(UsuarioDto data, int? idAtual = null)
        {
            var emailEmUso = await _context.Usuarios
                .AnyAsync(x => x.Email == data.Email && x.Id != idAtual);

            if (emailEmUso)
            {
                throw new ArgumentException("Já existe um usuário com este e-mail.");
            }

            var cpfEmUso = await _context.Usuarios
                .AnyAsync(x => x.Cpf == data.Cpf && x.Id != idAtual);

            if (cpfEmUso)
            {
                throw new ArgumentException("Já existe um usuário com este CPF.");
            }
        }
    }
}