using System.ComponentModel.DataAnnotations;

namespace Servicelogg.Api.Dtos;

public sealed record RefreshRequest([Required] string RefreshToken);
