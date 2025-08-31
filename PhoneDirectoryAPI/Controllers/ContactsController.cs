using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using PhoneDirectoryAPI.DTOs;
using PhoneDirectoryAPI.Models;
using PhoneDirectoryAPI.Services;

namespace PhoneDirectoryAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Produces("application/json")]
    public class ContactsController : ControllerBase
    {
        private readonly IContactService _contactService;
        private readonly IMapper _mapper;
        private readonly ILogger<ContactsController> _logger;

        public ContactsController(IContactService contactService, IMapper mapper, ILogger<ContactsController> logger)
        {
            _contactService = contactService;
            _mapper = mapper;
            _logger = logger;
        }

        /// <summary>
        /// Obtém todos os contatos da lista telefônica
        /// </summary>
        /// <returns>Lista de contatos</returns>
        /// <response code="200">Retorna a lista de contatos</response>
        [HttpGet]
        [ProducesResponseType(typeof(IEnumerable<ContactDto>), StatusCodes.Status200OK)]
        public async Task<ActionResult<IEnumerable<ContactDto>>> GetAll()
        {
            try
            {
                _logger.LogInformation("Buscando todos os contatos");
                var contacts = await _contactService.GetAllAsync();
                var contactDtos = _mapper.Map<IEnumerable<ContactDto>>(contacts);

                _logger.LogInformation("Encontrados {Count} contatos", contactDtos.Count());
                return Ok(contactDtos);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao buscar todos os contatos");
                return StatusCode(500, new { message = "Erro interno do servidor", details = ex.Message });
            }
        }

        /// <summary>
        /// Obtém um contato específico pelo ID
        /// </summary>
        /// <param name="id">ID do contato</param>
        /// <returns>Contato encontrado</returns>
        /// <response code="200">Retorna o contato encontrado</response>
        /// <response code="404">Contato não encontrado</response>
        /// <response code="400">ID inválido</response>
        [HttpGet("{id}")]
        [ProducesResponseType(typeof(ContactDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<ContactDto>> GetById(string id)
        {
            try
            {
                if (string.IsNullOrEmpty(id) || id.Length != 24)
                {
                    return BadRequest(new { message = "ID deve ter 24 caracteres" });
                }

                _logger.LogInformation("Buscando contato com ID: {Id}", id);
                var contact = await _contactService.GetByIdAsync(id);

                if (contact == null)
                {
                    _logger.LogWarning("Contato com ID {Id} não encontrado", id);
                    return NotFound(new { message = $"Contato com ID {id} não foi encontrado" });
                }

                var contactDto = _mapper.Map<ContactDto>(contact);
                return Ok(contactDto);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao buscar contato com ID: {Id}", id);
                return StatusCode(500, new { message = "Erro interno do servidor", details = ex.Message });
            }
        }

        /// <summary>
        /// Busca contatos por termo de pesquisa
        /// </summary>
        /// <param name="searchTerm">Termo para busca em nome, email ou telefone</param>
        /// <returns>Lista de contatos encontrados</returns>
        /// <response code="200">Retorna os contatos encontrados</response>
        [HttpGet("search")]
        [ProducesResponseType(typeof(IEnumerable<ContactDto>), StatusCodes.Status200OK)]
        public async Task<ActionResult<IEnumerable<ContactDto>>> Search([FromQuery] string searchTerm)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(searchTerm))
                {
                    return Ok(new List<ContactDto>());
                }

                _logger.LogInformation("Buscando contatos com termo: {SearchTerm}", searchTerm);
                var contacts = await _contactService.SearchAsync(searchTerm);
                var contactDtos = _mapper.Map<IEnumerable<ContactDto>>(contacts);

                _logger.LogInformation("Encontrados {Count} contatos para o termo '{SearchTerm}'", contactDtos.Count(), searchTerm);
                return Ok(contactDtos);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro na busca com termo: {SearchTerm}", searchTerm);
                return StatusCode(500, new { message = "Erro interno do servidor", details = ex.Message });
            }
        }

        /// <summary>
        /// Cria um novo contato na lista telefônica
        /// </summary>
        /// <param name="createContactDto">Dados do contato a ser criado</param>
        /// <returns>Contato criado</returns>
        /// <response code="201">Contato criado com sucesso</response>
        /// <response code="400">Dados inválidos</response>
        [HttpPost]
        [ProducesResponseType(typeof(ContactDto), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<ContactDto>> Create([FromBody] CreateContactDto createContactDto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }

                // Verificar se email já existe
                if (await _contactService.ExistsByEmailAsync(createContactDto.Email))
                {
                    return BadRequest(new { message = "Este email já está cadastrado" });
                }

                // Verificar se telefone já existe
                if (await _contactService.ExistsByTelefoneAsync(createContactDto.Telefone))
                {
                    return BadRequest(new { message = "Este telefone já está cadastrado" });
                }

                _logger.LogInformation("Criando novo contato: {Nome}", createContactDto.Nome);

                var contact = _mapper.Map<Contact>(createContactDto);
                var createdContact = await _contactService.CreateAsync(contact);
                var contactDto = _mapper.Map<ContactDto>(createdContact);

                _logger.LogInformation("Contato criado com sucesso. ID: {Id}", createdContact.Id);
                return CreatedAtAction(nameof(GetById), new { id = createdContact.Id }, contactDto);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao criar contato: {Nome}", createContactDto.Nome);
                return StatusCode(500, new { message = "Erro interno do servidor", details = ex.Message });
            }
        }

        /// <summary>
        /// Atualiza os dados de um contato existente
        /// </summary>
        /// <param name="id">ID do contato</param>
        /// <param name="updateContactDto">Novos dados do contato</param>
        /// <returns>Resultado da operação</returns>
        /// <response code="204">Contato atualizado com sucesso</response>
        /// <response code="404">Contato não encontrado</response>
        /// <response code="400">Dados inválidos</response>
        [HttpPut("{id}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Update(string id, [FromBody] UpdateContactDto updateContactDto)
        {
            try
            {
                if (string.IsNullOrEmpty(id) || id.Length != 24)
                {
                    return BadRequest(new { message = "ID deve ter 24 caracteres" });
                }

                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }

                // Verificar se contato existe
                var existingContact = await _contactService.GetByIdAsync(id);
                if (existingContact == null)
                {
                    return NotFound(new { message = $"Contato com ID {id} não foi encontrado" });
                }

                // Verificar se email já existe (excluindo o próprio contato)
                if (await _contactService.ExistsByEmailAsync(updateContactDto.Email, id))
                {
                    return BadRequest(new { message = "Este email já está cadastrado por outro contato" });
                }

                // Verificar se telefone já existe (excluindo o próprio contato)
                if (await _contactService.ExistsByTelefoneAsync(updateContactDto.Telefone, id))
                {
                    return BadRequest(new { message = "Este telefone já está cadastrado por outro contato" });
                }

                _logger.LogInformation("Atualizando contato ID: {Id}", id);

                var contact = _mapper.Map<Contact>(updateContactDto);
                contact.Id = id;
                contact.CriadoEm = existingContact.CriadoEm; // Preservar data de criação

                var updated = await _contactService.UpdateAsync(id, contact);

                if (!updated)
                {
                    return NotFound(new { message = $"Contato com ID {id} não foi encontrado" });
                }

                _logger.LogInformation("Contato atualizado com sucesso. ID: {Id}", id);
                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao atualizar contato ID: {Id}", id);
                return StatusCode(500, new { message = "Erro interno do servidor", details = ex.Message });
            }
        }

        /// <summary>
        /// Remove um contato da lista telefônica
        /// </summary>
        /// <param name="id">ID do contato</param>
        /// <returns>Resultado da operação</returns>
        /// <response code="204">Contato removido com sucesso</response>
        /// <response code="404">Contato não encontrado</response>
        /// <response code="400">ID inválido</response>
        [HttpDelete("{id}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Delete(string id)
        {
            try
            {
                if (string.IsNullOrEmpty(id) || id.Length != 24)
                {
                    return BadRequest(new { message = "ID deve ter 24 caracteres" });
                }

                _logger.LogInformation("Removendo contato ID: {Id}", id);

                var deleted = await _contactService.DeleteAsync(id);

                if (!deleted)
                {
                    _logger.LogWarning("Tentativa de remover contato inexistente. ID: {Id}", id);
                    return NotFound(new { message = $"Contato com ID {id} não foi encontrado" });
                }

                _logger.LogInformation("Contato removido com sucesso. ID: {Id}", id);
                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao remover contato ID: {Id}", id);
                return StatusCode(500, new { message = "Erro interno do servidor", details = ex.Message });
            }
        }
    }
}