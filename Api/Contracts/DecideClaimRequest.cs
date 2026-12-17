using System.Text.Json.Serialization;

namespace Api.Contracts;

public record DecideClaimRequest([property: JsonRequired] bool Approve, Guid Version);