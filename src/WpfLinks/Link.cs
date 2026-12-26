// SPDX-License-Identifier: MPL-2.0
namespace WpfLinks;

/// <summary>A connection between two endpoint IDs in the same host.</summary>
/// <param name="Source">The ID where the gesture began.</param>
/// <param name="Target">The ID where the gesture ended.</param>
public sealed record Link(string Source, string Target);
