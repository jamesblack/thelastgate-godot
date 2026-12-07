using System.Threading;
using System.Threading.Tasks;
using TheLastGate.Items.Catalogue;
using TheLastGate.Items.Seen;

namespace TheLastGate.Help;

public interface IItemCatalogue
{
    Task<CatalogueSearch> Search(ItemFilter filter, string sortBy, bool descending, CancellationToken token);
}
