using System.ComponentModel.DataAnnotations;

namespace Servicelogg.Api.Dtos;

public record LoginRequest([Required] string Email, [Required] string Password);
