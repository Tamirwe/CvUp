using DataModelsLibrary.Models;
using DataModelsLibrary.Queries;
using OpenAiLibrary;
using OpenAiLibrary.SearchCvs;

namespace AiLibrary.SearchCvs
{
    public class SearchCvsService : ISearchCvsService
    {
        private readonly IOpenAiSearchCvsService _searchCvsOpenAi;
        private readonly IAiQueries _aiQueries;

        public SearchCvsService(IOpenAiSearchCvsService searchCvsOpenAi, IAiQueries aiQueries)
        {
            _searchCvsOpenAi = searchCvsOpenAi;
            _aiQueries = aiQueries;
        }

        public async Task<List<AiCandidateSearchModel>> SearchCvs(string AiSearchPhrase, List<int>? candidateIds = null, int limit = 20)
        {
            // null searches all candidates. An empty list means nobody passed the filter, so skip the paid embedding call.
            if (candidateIds is { Count: 0 })
                return [];

            float[] queryVector = await _searchCvsOpenAi.EmbedSearchQuery(AiSearchPhrase);
            return await _aiQueries.SearchCvsByEmbedding(queryVector, candidateIds, limit);
        }
    }
}
