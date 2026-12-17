-- The four HNSW indexes on analyzed_cvs take about 390 MB, a third of the database, and no query can use them.
-- The only vector search (AiQueries.SearchCvsByEmbedding) orders by a weighted sum of the four distances, and an
-- HNSW index can only serve "order by one_column <=> value". The embedding columns themselves are not changed.
-- To undo, for each of titles, skills, summary and companies:
--   create index idx_analyzed_cvs_titles_emb on public.analyzed_cvs using hnsw (titles_embedding vector_cosine_ops);

drop index if exists public.idx_analyzed_cvs_titles_emb;
drop index if exists public.idx_analyzed_cvs_skills_emb;
drop index if exists public.idx_analyzed_cvs_summary_emb;
drop index if exists public.idx_analyzed_cvs_companies_emb;
