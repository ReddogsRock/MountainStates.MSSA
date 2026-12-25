using Microsoft.EntityFrameworkCore;
using MountainStates.MSSA.Module.MSSA_Entries.Enums;
using MountainStates.MSSA.Module.MSSA_Entries.Models;
using MountainStates.MSSA.Module.MSSA_Events.Models;
using MountainStates.MSSA.Module.MSSA_Handlers.Data;
using MountainStates.MSSA.Module.MSSA_Results.Repository;
using MountainStates.MSSA.Module.MSSA_Results.Utilities;
using OfficeOpenXml;
using Oqtane.Modules;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace MountainStates.MSSA.Module.MSSA_Entries.Repository
{
    public class MSSA_EntryRepository : IMSSA_EntryRepository, ITransientService
    {
        private readonly IDbContextFactory<MSSADbContext> _dbContextFactory;

        public MSSA_EntryRepository(IDbContextFactory<MSSADbContext> dbContextFactory)
        {
            _dbContextFactory = dbContextFactory;
            MSSA_ResultRepository.EnsureExcelLicenseSet();
        }

        public async Task<IEnumerable<MSSA_Entry>> GetEntriesAsync(int moduleId)
        {
            using var db = await _dbContextFactory.CreateDbContextAsync();

            var entries = await (from e in db.MSSA_Entries
                                 join h in db.MSSA_Handlers on e.HandlerId equals h.HandlerId
                                 join d in db.MSSA_Dogs on e.DogId equals d.DogId
                                 join c in db.MSSA_Classes on e.ClassId equals c.ClassId
                                 join t in db.MSSA_Trials on e.TrialId equals t.TrialId
                                 join ev in db.MSSA_Events on t.EventId equals ev.EventId
                                 select new MSSA_Entry
                                 {
                                     EntryId = e.EntryId,
                                     TrialId = e.TrialId,
                                     HandlerId = e.HandlerId,
                                     DogId = e.DogId,
                                     ClassId = e.ClassId,
                                     RunOrder = e.RunOrder,
                                     Placing = e.Placing,
                                     RunTime = e.RunTime,
                                     TieBreakerTime = e.TieBreakerTime,
                                     ObstacleScore1 = e.ObstacleScore1,
                                     ObstacleScore2 = e.ObstacleScore2,
                                     ObstacleScore3 = e.ObstacleScore3,
                                     ObstacleScore4 = e.ObstacleScore4,
                                     ObstacleScore5 = e.ObstacleScore5,
                                     ObstacleScore6 = e.ObstacleScore6,
                                     ObstacleScore7 = e.ObstacleScore7,
                                     ObstacleScore8 = e.ObstacleScore8,
                                     ObstacleScore9 = e.ObstacleScore9,
                                     Penalty = e.Penalty,
                                     TrialPoints = e.TrialPoints,
                                     EnteredTotalScore = e.EnteredTotalScore,
                                     HandlerIsMSSAMember = e.HandlerIsMSSAMember,
                                     IsPaid = e.IsPaid,
                                     Comments = e.Comments,
                                     CreatedDate = e.CreatedDate,
                                     ModifiedDate = e.ModifiedDate,
                                     EnteredBy = e.EnteredBy,
                                     ModifiedBy = e.ModifiedBy,
                                     HandlerName = h.FullName,
                                     DogName = d.Name,
                                     ClassName = c.ClassName,
                                     SubClassName = c.SubClassName,
                                     Stock = t.Stock,
                                     EventName = ev.EventName,
                                     TrialDate = t.TrialDate,
                                     Year = ev.PointYear ?? t.TrialDate.Year,
                                     EventCreatedByUserId = ev.CreatedByUserId,
                                     TrialScorekeeperUserId = t.ScorekeeperUserId
                                 })
                                .OrderByDescending(e => e.TrialDate)
                                .ToListAsync();

            await ApplyFuturityMarkerAsync(db, entries);

            return entries;
        }

        public async Task<IEnumerable<EntryListItem>> GetTrialEntriesAsync(int trialId)
        {
            using var db = await _dbContextFactory.CreateDbContextAsync();

            var entries = await (from e in db.MSSA_Entries
                                 join h in db.MSSA_Handlers on e.HandlerId equals h.HandlerId
                                 join d in db.MSSA_Dogs on e.DogId equals d.DogId
                                 join c in db.MSSA_Classes on e.ClassId equals c.ClassId
                                 join t in db.MSSA_Trials on e.TrialId equals t.TrialId
                                 join ev in db.MSSA_Events on t.EventId equals ev.EventId
                                 where e.TrialId == trialId
                                 orderby c.PrintOrder, e.RunOrder  // Move ordering here, before select
                                 select new EntryListItem
                                 {
                                     EntryId = e.EntryId,
                                     TrialId = e.TrialId,
                                     DogId = e.DogId,
                                     HandlerId = e.HandlerId,
                                     HandlerName = h.FullName,
                                     DogName = d.Name,
                                     ClassName = c.ClassName,
                                     SubClassName = c.SubClassName,
                                     RunOrder = e.RunOrder,
                                     Placing = e.Placing,
                                     TrialPoints = e.TrialPoints,
                                     RunTime = e.RunTime,
                                     TieBreakerTime = e.TieBreakerTime,
                                     ObstacleScore1 = e.ObstacleScore1,
                                     ObstacleScore2 = e.ObstacleScore2,
                                     ObstacleScore3 = e.ObstacleScore3,
                                     ObstacleScore4 = e.ObstacleScore4,
                                     ObstacleScore5 = e.ObstacleScore5,
                                     ObstacleScore6 = e.ObstacleScore6,
                                     ObstacleScore7 = e.ObstacleScore7,
                                     ObstacleScore8 = e.ObstacleScore8,
                                     ObstacleScore9 = e.ObstacleScore9,
                                     Penalty = e.Penalty,
                                     Comments = e.Comments,
                                     EnteredTotalScore = e.EnteredTotalScore,
                                     IsPaid = e.IsPaid,
                                     TotalScore = e.EnteredTotalScore ??
                                                 (e.ObstacleScore1 ?? 0) + (e.ObstacleScore2 ?? 0) +
                                                 (e.ObstacleScore3 ?? 0) + (e.ObstacleScore4 ?? 0) +
                                                 (e.ObstacleScore5 ?? 0) + (e.ObstacleScore6 ?? 0) +
                                                 (e.ObstacleScore7 ?? 0) + (e.ObstacleScore8 ?? 0) +
                                                 (e.ObstacleScore9 ?? 0) - (e.Penalty ?? 0),
                                     EventName = ev.EventName,
                                     TrialDate = t.TrialDate,
                                     Stock = t.Stock,
                                     Year = ev.PointYear ?? t.TrialDate.Year,
                                     EventCreatedByUserId = ev.CreatedByUserId,
                                     TrialScorekeeperUserId = t.ScorekeeperUserId,
                                     EventResultsApprovalStatus = ev.ResultsApprovalStatus
                                 })
                                .ToListAsync();

            await ApplyFuturityMarkerAsync(db, entries);

            return entries;
        }

        public async Task<MSSA_Entry> GetEntryAsync(int entryId)
        {
            using var db = await _dbContextFactory.CreateDbContextAsync();

            var entry = await (from e in db.MSSA_Entries
                               join h in db.MSSA_Handlers on e.HandlerId equals h.HandlerId
                               join d in db.MSSA_Dogs on e.DogId equals d.DogId
                               join c in db.MSSA_Classes on e.ClassId equals c.ClassId
                               join t in db.MSSA_Trials on e.TrialId equals t.TrialId
                               join ev in db.MSSA_Events on t.EventId equals ev.EventId
                               where e.EntryId == entryId
                               select new MSSA_Entry
                               {
                                   EntryId = e.EntryId,
                                   TrialId = e.TrialId,
                                   HandlerId = e.HandlerId,
                                   DogId = e.DogId,
                                   ClassId = e.ClassId,
                                   RunOrder = e.RunOrder,
                                   Placing = e.Placing,
                                   RunTime = e.RunTime,
                                   TieBreakerTime = e.TieBreakerTime,
                                   ObstacleScore1 = e.ObstacleScore1,
                                   ObstacleScore2 = e.ObstacleScore2,
                                   ObstacleScore3 = e.ObstacleScore3,
                                   ObstacleScore4 = e.ObstacleScore4,
                                   ObstacleScore5 = e.ObstacleScore5,
                                   ObstacleScore6 = e.ObstacleScore6,
                                   ObstacleScore7 = e.ObstacleScore7,
                                   ObstacleScore8 = e.ObstacleScore8,
                                   ObstacleScore9 = e.ObstacleScore9,
                                   Penalty = e.Penalty,
                                   TrialPoints = e.TrialPoints,
                                   EnteredTotalScore = e.EnteredTotalScore,
                                   HandlerIsMSSAMember = e.HandlerIsMSSAMember,
                                   IsPaid = e.IsPaid,
                                   Comments = e.Comments,
                                   CreatedDate = e.CreatedDate,
                                   ModifiedDate = e.ModifiedDate,
                                   EnteredBy = e.EnteredBy,
                                   ModifiedBy = e.ModifiedBy,
                                   HandlerName = h.FullName,
                                   DogName = d.Name,
                                   ClassName = c.ClassName,
                                   SubClassName = c.SubClassName,
                                   Stock = t.Stock,
                                   EventName = ev.EventName,
                                   TrialDate = t.TrialDate,
                                   Year = ev.PointYear ?? t.TrialDate.Year,
                                   EventCreatedByUserId = ev.CreatedByUserId,
                                   TrialScorekeeperUserId = t.ScorekeeperUserId
                               })
                              .FirstOrDefaultAsync();

            if (entry != null)
            {
                await ApplyFuturityMarkerAsync(db, new List<MSSA_Entry> { entry });
            }

            return entry;
        }

        public async Task<MSSA_Entry> AddEntryAsync(MSSA_Entry entry)
        {
            using var db = await _dbContextFactory.CreateDbContextAsync();

            entry.CreatedDate = DateTime.UtcNow;
            entry.ModifiedDate = DateTime.UtcNow;

            db.MSSA_Entries.Add(entry);
            await db.SaveChangesAsync();

            return entry;
        }

        public async Task<MSSA_Entry> UpdateEntryAsync(MSSA_Entry entry)
        {
            using var db = await _dbContextFactory.CreateDbContextAsync();

            entry.ModifiedDate = DateTime.UtcNow;

            db.Entry(entry).State = EntityState.Modified;
            await db.SaveChangesAsync();

            return entry;
        }

        public async Task DeleteEntryAsync(int entryId)
        {
            using var db = await _dbContextFactory.CreateDbContextAsync();

            var entry = await db.MSSA_Entries.FindAsync(entryId);
            if (entry != null)
            {
                db.MSSA_Entries.Remove(entry);
                await db.SaveChangesAsync();
            }
        }

        // Resolves the owner of the Event a Trial belongs to, for authorizing entry
        // creation before an Entry row exists to carry EventCreatedByUserId itself.
        public async Task<int?> GetEventOwnerForTrialAsync(int trialId)
        {
            using var db = await _dbContextFactory.CreateDbContextAsync();

            return await (from t in db.MSSA_Trials
                          join ev in db.MSSA_Events on t.EventId equals ev.EventId
                          where t.TrialId == trialId
                          select ev.CreatedByUserId)
                         .FirstOrDefaultAsync();
        }

        // Mirrors GetEventOwnerForTrialAsync above, but for a team member added via
        // MSSA_EventTeamMembers instead of the event's own creator.
        public async Task<bool> IsUserOnEventTeamForTrialAsync(int trialId, int userId)
        {
            using var db = await _dbContextFactory.CreateDbContextAsync();

            return await (from t in db.MSSA_Trials
                          join tm in db.MSSA_EventTeamMembers on t.EventId equals tm.EventId
                          where t.TrialId == trialId && tm.UserId == userId
                          select tm.EventTeamMemberId)
                         .AnyAsync();
        }

        // Builds a proposed run order for every entry in the trial (all classes at
        // once), NOT persisted - the caller reviews/edits this list and calls
        // SaveRunOrderAsync to actually commit it. Re-running this discards any
        // previous proposal; it always starts fresh from every entry in the trial,
        // including ones that already have a RunOrder from an earlier generation.
        public async Task<List<RunOrderEntry>> GetProposedRunOrderAsync(int trialId)
        {
            using var db = await _dbContextFactory.CreateDbContextAsync();

            var entries = await (from e in db.MSSA_Entries
                                 join h in db.MSSA_Handlers on e.HandlerId equals h.HandlerId
                                 join d in db.MSSA_Dogs on e.DogId equals d.DogId
                                 join c in db.MSSA_Classes on e.ClassId equals c.ClassId
                                 where e.TrialId == trialId
                                 select new RunOrderEntry
                                 {
                                     EntryId = e.EntryId,
                                     TrialId = e.TrialId,
                                     ClassId = e.ClassId,
                                     ClassName = c.ClassName,
                                     SubClassName = c.SubClassName,
                                     DogName = d.Name,
                                     HandlerName = h.FullName
                                 })
                                .ToListAsync();

            var random = new Random();
            var ordered = new List<RunOrderEntry>();

            // Group by (ClassName, SubClassName), not ClassName alone - a class like
            // Open or Nursery can have two rows sharing the same ClassName but a
            // different SubClassName (On-foot vs Horseback), and matching on ClassName
            // alone would shuffle and number both together as one combined group.
            var classGroups = entries
                .Select(e => new { e.ClassName, e.SubClassName })
                .Distinct()
                .OrderBy(g => ClassRunOrder.IndexOf(g.ClassName))
                .ThenBy(g => g.ClassName)
                .ThenBy(g => g.SubClassName)
                .ToList();

            foreach (var group in classGroups)
            {
                var shuffled = entries
                    .Where(e => e.ClassName == group.ClassName && e.SubClassName == group.SubClassName)
                    .OrderBy(x => random.Next())
                    .ToList();

                // Starts back at 1 for every class/subclass, rather than continuing to
                // climb across the whole trial.
                int runOrder = 1;
                foreach (var entry in shuffled)
                {
                    entry.RunOrder = runOrder++;
                    ordered.Add(entry);
                }
            }

            return ordered;
        }

        // Persists a (possibly user-edited) run order proposal. Only EntryId and
        // RunOrder are used - the rest of RunOrderEntry is display-only. Returns the
        // same list back (matches ServiceBase.PostJsonAsync<T>'s same-type-in-and-out
        // constraint, same pattern as SaveEventOfferingsAsync).
        public async Task<List<RunOrderEntry>> SaveRunOrderAsync(List<RunOrderEntry> assignments)
        {
            using var db = await _dbContextFactory.CreateDbContextAsync();

            var entryIds = assignments.Select(a => a.EntryId).ToList();
            var entries = await db.MSSA_Entries
                .Where(e => entryIds.Contains(e.EntryId))
                .ToDictionaryAsync(e => e.EntryId);

            foreach (var assignment in assignments)
            {
                if (entries.TryGetValue(assignment.EntryId, out var entry))
                {
                    entry.RunOrder = assignment.RunOrder;
                    entry.ModifiedDate = DateTime.UtcNow;
                }
            }

            await db.SaveChangesAsync();

            return assignments;
        }

        // Applies re-uploaded scores to the matching entries by EntryId. Rows whose
        // EntryId doesn't match any entry are silently skipped (e.g. a row someone
        // added by hand, or an entry that was deleted since export) rather than failing
        // the whole import. Returns only the rows that were actually matched/updated
        // (matches ServiceBase.PostJsonAsync<T>'s same-type-in-and-out constraint) - the
        // caller compares this list's count against what it submitted to see if
        // anything was skipped.
        public async Task<List<ScoreImportRow>> ImportScoresAsync(List<ScoreImportRow> rows)
        {
            using var db = await _dbContextFactory.CreateDbContextAsync();

            var entryIds = rows.Select(r => r.EntryId).ToList();
            var entries = await db.MSSA_Entries
                .Where(e => entryIds.Contains(e.EntryId))
                .ToDictionaryAsync(e => e.EntryId);

            var updatedRows = new List<ScoreImportRow>();
            foreach (var row in rows)
            {
                if (!entries.TryGetValue(row.EntryId, out var entry))
                {
                    continue;
                }

                entry.ObstacleScore1 = row.ObstacleScore1;
                entry.ObstacleScore2 = row.ObstacleScore2;
                entry.ObstacleScore3 = row.ObstacleScore3;
                entry.ObstacleScore4 = row.ObstacleScore4;
                entry.ObstacleScore5 = row.ObstacleScore5;
                entry.ObstacleScore6 = row.ObstacleScore6;
                entry.ObstacleScore7 = row.ObstacleScore7;
                entry.ObstacleScore8 = row.ObstacleScore8;
                entry.ObstacleScore9 = row.ObstacleScore9;
                entry.Penalty = row.Penalty;
                entry.Placing = row.Placing;
                entry.TrialPoints = row.TrialPoints;
                entry.Comments = row.Comments;

                var runTime = TimeParsingHelper.ParseMinutesSeconds(row.RunTime);
                if (runTime.HasValue)
                {
                    entry.RunTime = runTime.Value;
                }

                var tieBreakerTime = TimeParsingHelper.ParseMinutesSeconds(row.TieBreakerTime);
                if (tieBreakerTime.HasValue)
                {
                    entry.TieBreakerTime = tieBreakerTime.Value;
                }

                entry.ModifiedDate = DateTime.UtcNow;
                updatedRows.Add(row);
            }

            await db.SaveChangesAsync();
            return updatedRows;
        }

        // Classes
        public async Task<IEnumerable<MSSA_Class>> GetClassesAsync()
        {
            using var db = await _dbContextFactory.CreateDbContextAsync();

            return await db.MSSA_Classes
                .Where(c => c.IsActive)
                .OrderBy(c => c.PrintOrder)
                .ToListAsync();
        }

        public async Task<MSSA_Class> GetClassAsync(int classId)
        {
            using var db = await _dbContextFactory.CreateDbContextAsync();

            return await db.MSSA_Classes
                .FirstOrDefaultAsync(c => c.ClassId == classId);
        }

        private static readonly string[] ScoringWorkbookHeaders =
        {
            "EntryId", "RunOrder", "Handler", "Dog",
            "#1", "#2", "#3", "#4", "#5", "#6", "#7", "#8", "#9",
            "Penalty", "TieBreakerTime", "RunTime", "Placing", "Points", "Comments"
        };

        public async Task<byte[]> GenerateScoringWorkbookAsync(int trialId, string classKey)
        {
            using var db = await _dbContextFactory.CreateDbContextAsync();

            var entries = await db.MSSA_Entries.Where(e => e.TrialId == trialId).ToListAsync();

            var handlerIds = entries.Select(e => e.HandlerId).Distinct().ToList();
            var handlers = await db.MSSA_Handlers
                .Where(h => handlerIds.Contains(h.HandlerId))
                .ToDictionaryAsync(h => h.HandlerId, h => h.FullName);

            var dogIds = entries.Select(e => e.DogId).Distinct().ToList();
            var dogs = await db.MSSA_Dogs
                .Where(d => dogIds.Contains(d.DogId))
                .ToDictionaryAsync(d => d.DogId, d => d.Name);

            var classIds = entries.Select(e => e.ClassId).Distinct().ToList();
            var classes = await db.MSSA_Classes
                .Where(c => classIds.Contains(c.ClassId))
                .ToDictionaryAsync(c => c.ClassId);

            // One worksheet tab per Class, in PrintOrder - classKey narrows this down to
            // just the one class picked from the Scribe Sheet dropdown, if any.
            var groups = entries
                .GroupBy(e => e.ClassId)
                .Select(g =>
                {
                    classes.TryGetValue(g.Key, out var classInfo);
                    return new
                    {
                        classInfo,
                        rows = g.OrderBy(e => e.RunOrder ?? int.MaxValue).ToList()
                    };
                })
                .Where(g => string.IsNullOrEmpty(classKey) ||
                    $"{g.classInfo?.ClassName}|{g.classInfo?.SubClassName}" == classKey)
                .OrderBy(g => g.classInfo?.PrintOrder ?? int.MaxValue)
                .ToList();

            using var package = new ExcelPackage();
            var usedSheetNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var group in groups)
            {
                var sheetName = UniqueSheetName($"{group.classInfo?.ClassName} {group.classInfo?.SubClassName}".Trim(), usedSheetNames);
                var ws = package.Workbook.Worksheets.Add(sheetName);

                for (int col = 0; col < ScoringWorkbookHeaders.Length; col++)
                {
                    ws.Cells[1, col + 1].Value = ScoringWorkbookHeaders[col];
                }

                using (var headerRange = ws.Cells[1, 1, 1, ScoringWorkbookHeaders.Length])
                {
                    headerRange.Style.Font.Bold = true;
                    headerRange.Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                    headerRange.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightGray);
                }

                int row = 2;
                foreach (var e in group.rows)
                {
                    ws.Cells[row, 1].Value = e.EntryId;
                    ws.Cells[row, 2].Value = e.RunOrder;
                    ws.Cells[row, 3].Value = handlers.TryGetValue(e.HandlerId, out var hn) ? hn : "";
                    ws.Cells[row, 4].Value = dogs.TryGetValue(e.DogId, out var dn) ? dn : "";
                    ws.Cells[row, 5].Value = e.ObstacleScore1;
                    ws.Cells[row, 6].Value = e.ObstacleScore2;
                    ws.Cells[row, 7].Value = e.ObstacleScore3;
                    ws.Cells[row, 8].Value = e.ObstacleScore4;
                    ws.Cells[row, 9].Value = e.ObstacleScore5;
                    ws.Cells[row, 10].Value = e.ObstacleScore6;
                    ws.Cells[row, 11].Value = e.ObstacleScore7;
                    ws.Cells[row, 12].Value = e.ObstacleScore8;
                    ws.Cells[row, 13].Value = e.ObstacleScore9;
                    ws.Cells[row, 14].Value = e.Penalty;
                    ws.Cells[row, 15].Value = TimeParsingHelper.Format(e.TieBreakerTime);
                    ws.Cells[row, 16].Value = TimeParsingHelper.Format(e.RunTime);
                    ws.Cells[row, 17].Value = e.Placing;
                    ws.Cells[row, 18].Value = e.TrialPoints;
                    ws.Cells[row, 19].Value = e.Comments;
                    row++;
                }

                if (ws.Dimension != null)
                {
                    ws.Cells[ws.Dimension.Address].AutoFitColumns();
                }
            }

            if (package.Workbook.Worksheets.Count == 0)
            {
                package.Workbook.Worksheets.Add("Scoring Sheet");
            }

            return package.GetAsByteArray();
        }

        // Excel sheet names: 31 chars max, and can't contain : \ / ? * [ ]. Falls back to
        // "Class" for an entry whose class couldn't be resolved, and de-dupes if two
        // classes land on the same sanitized name (e.g. both Nursery rows lose their
        // On-foot/Horseback distinction once truncated).
        private static string UniqueSheetName(string rawName, HashSet<string> usedNames)
        {
            var invalidChars = new[] { ':', '\\', '/', '?', '*', '[', ']' };
            var sanitized = string.IsNullOrWhiteSpace(rawName) ? "Class" : rawName;
            foreach (var c in invalidChars)
            {
                sanitized = sanitized.Replace(c, '-');
            }
            if (sanitized.Length > 31)
            {
                sanitized = sanitized.Substring(0, 31);
            }

            var candidate = sanitized;
            int suffix = 2;
            while (!usedNames.Add(candidate))
            {
                var suffixText = $" ({suffix})";
                candidate = sanitized.Substring(0, Math.Min(sanitized.Length, 31 - suffixText.Length)) + suffixText;
                suffix++;
            }

            return candidate;
        }

        // Appends "+" to DogName for any entry where the dog was enrolled in Futurity
        // for that entry's year - applies across all classes, not just Nursery (policy
        // change: previously gated to Nursery, now every entry by a nominated dog in
        // their nomination year gets marked).
        //
        // NOTE: Year here is sourced from MSSA_Events.PointYear (falling back to
        // TrialDate.Year), and PointYear is stored inconsistently - some rows 2-digit
        // (e.g. 24), others full 4-digit (e.g. 2024) - while
        // MSSA_DogFuturityParticipation.Year is always 4-digit. Normalize before comparing.
        private static async Task ApplyFuturityMarkerAsync(MSSADbContext db, List<MSSA_Entry> entries)
        {
            if (!entries.Any())
            {
                return;
            }

            var years = entries.Select(e => NormalizeYear(e.Year)).Distinct().ToList();
            var dogIds = entries.Select(e => e.DogId).Distinct().ToList();

            var futurityPairs = await db.MSSA_DogFuturityParticipation
                .Where(f => years.Contains(f.Year) && dogIds.Contains(f.DogId))
                .Select(f => new { f.DogId, f.Year })
                .ToListAsync();

            var futuritySet = new HashSet<(int DogId, int Year)>(futurityPairs.Select(f => (f.DogId, f.Year)));

            foreach (var entry in entries)
            {
                if (futuritySet.Contains((entry.DogId, NormalizeYear(entry.Year))))
                {
                    entry.DogName += "+";
                }
            }
        }

        // Same as above, for the trial-scoped list projection (EntryListItem).
        private static async Task ApplyFuturityMarkerAsync(MSSADbContext db, List<EntryListItem> entries)
        {
            if (!entries.Any())
            {
                return;
            }

            var years = entries.Select(e => NormalizeYear(e.Year)).Distinct().ToList();
            var dogIds = entries.Select(e => e.DogId).Distinct().ToList();

            var futurityPairs = await db.MSSA_DogFuturityParticipation
                .Where(f => years.Contains(f.Year) && dogIds.Contains(f.DogId))
                .Select(f => new { f.DogId, f.Year })
                .ToListAsync();

            var futuritySet = new HashSet<(int DogId, int Year)>(futurityPairs.Select(f => (f.DogId, f.Year)));

            foreach (var entry in entries)
            {
                if (futuritySet.Contains((entry.DogId, NormalizeYear(entry.Year))))
                {
                    entry.DogName += "+";
                }
            }
        }

        // Converts a possibly-2-digit legacy year (e.g. 24) to full 4-digit form (2024).
        // Leaves already-4-digit years untouched.
        private static int NormalizeYear(int year) => year < 100 ? 2000 + year : year;
    }
}