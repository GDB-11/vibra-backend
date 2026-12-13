namespace Vibra.Modules.Library.Domain;

/// <summary>Una pista dentro de una lista. La misma pista puede tener varias entradas.</summary>
internal sealed record PlaylistEntry(Guid EntryCode, long TrackId);
