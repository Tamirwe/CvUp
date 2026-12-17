using Database.models;
using DataModelsLibrary.Models;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace DataModelsLibrary.Queries
{
    public partial class PositionsQueries : IPositionsQueries
    {
        public async Task<List<keywordsGroupModel>> GetKeywordsGroups(int companyId)
        {
            using (var dbContext = new cvupdbContext())
            {
                var query = (from s in dbContext.keywords_groups
                             where s.company_id == companyId
                             orderby s.name
                             select new keywordsGroupModel
                             {
                                 id = s.id,
                                 name = s.name,
                             });

                var lst = await query.ToListAsync();

                return lst;
            }
        }

        public async Task SaveKeywordsGroup(int companyId, keywordsGroupModel keywordsGroup)
        {
            using (var dbContext = new cvupdbContext())
            {
                if (keywordsGroup.id != null)
                {
                    var rec = await dbContext.keywords_groups.Where(x => x.company_id == companyId && x.id == keywordsGroup.id).FirstAsync();
                    rec.name = keywordsGroup.name;
                    rec.updated = DateTime.Now;
                    dbContext.keywords_groups.Update(rec);
                }
                else
                {
                    dbContext.keywords_groups.Add(new keywords_group
                    {
                        company_id = companyId,
                        name = keywordsGroup.name,
                    });
                }

                await dbContext.SaveChangesAsync();
            }
        }

        public async Task DeleteKeywordsGroup(int companyId, int id)
        {
            using (var dbContext = new cvupdbContext())
            {
                var rec = await dbContext.keywords_groups.Where(x => x.company_id == companyId && x.id == id).FirstAsync();
                dbContext.keywords_groups.Remove(rec);
                await dbContext.SaveChangesAsync();
            }
        }

        public async Task<List<keywordModel>> GetKeywords(int companyId)
        {
            using (var dbContext = new cvupdbContext())
            {
                var query = (from s in dbContext.keywords
                             where s.company_id == companyId
                             orderby s.group_id
                             select new keywordModel
                             {
                                 id = s.id,
                                 nameHe = s.name_he,
                                 nameEn = s.name_en,
                                 groupId = s.group_id,
                                 updated = s.updated,
                             });

                var lst = await query.ToListAsync();

                return lst;
            }
        }

        public async Task SaveKeyword(int companyId, keywordModel keyword)
        {
            using (var dbContext = new cvupdbContext())
            {
                if (keyword.id != null)
                {
                    var rec = await dbContext.keywords.Where(x => x.company_id == companyId && x.id == keyword.id).FirstAsync();
                    rec.name_he = keyword.nameHe;
                    rec.name_en = keyword.nameEn;
                    rec.group_id = keyword.groupId;
                    rec.updated = DateTime.Now;
                    dbContext.keywords.Update(rec);
                }
                else
                {
                    dbContext.keywords.Add(new keyword
                    {
                        company_id = companyId,
                        name_he = keyword.nameHe,
                        name_en = keyword.nameEn,
                        group_id = keyword.groupId,
                    });
                }

                await dbContext.SaveChangesAsync();
            }
        }

        public async Task DeleteKeyword(int companyId, int id)
        {
            using (var dbContext = new cvupdbContext())
            {
                var rec = await dbContext.keywords.Where(x => x.company_id == companyId && x.id == id).FirstAsync();
                dbContext.keywords.Remove(rec);
                await dbContext.SaveChangesAsync();
            }
        }
    }
}
