using System;
using System.Collections.Generic;
using MediaBrowser.Model.Dto;

namespace Jellyfin.Api.Models.LibraryDtos;

/// <summary>
/// The collections an item belongs to with all their items.
/// </summary>
/// <param name="Collections">The collections.</param>
/// <param name="Libraries">The libraries of the items.</param>
/// <param name="Items">The items of all collections, each one once.</param>
public record ItemCollectionsDto(
    IReadOnlyList<ItemCollectionsDto.Group> Collections,
    IReadOnlyList<ItemCollectionsDto.Group> Libraries,
    IReadOnlyList<BaseItemDto> Items)
{
    /// <summary>
    /// The items that a collection or library holds.
    /// </summary>
    /// <param name="Id">The id of the collection or library.</param>
    /// <param name="Name">The name of the collection or library.</param>
    /// <param name="ItemIds">The ids of its items.</param>
    public record Group(Guid Id, string Name, IReadOnlyList<Guid> ItemIds);
}
