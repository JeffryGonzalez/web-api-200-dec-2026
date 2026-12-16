using Polecat;
using Polecat.Linq;

namespace Issues.Reports;


public static class VipHandler
{
    public static async Task<ReportForSoftwareCenter> Handle(CheckVipStatusFor command, IDocumentSession session, ILogger logger)

    {
        logger.LogInformation("Checking vip status");
        var entity = await session.Query<ReportEntity>()
            .Where(r => r.Id == command.Id)
            .SingleAsync();
        await Task.Delay(1000);
        logger.LogInformation("Vip status for {who}", entity.ReportedBy);
        // call another api in a minute.. maybe.
        var isVip = DateTimeOffset.Now.Minute % 2 == 0;
        entity.IsVip = isVip;

        var messageToSoftware = new ReportForSoftwareCenter
        {
            Id = entity.Id,
            TitleId = entity.TitleId,
            IsVip = isVip,
            Description = entity.Description,
            ReportedAt = entity.ReportedAt,
            ReportedBy = entity.ReportedBy
        };
        session.Store(entity);
        await session.SaveChangesAsync();
        return messageToSoftware;

    }
}

/*
 * 
 * 
POST https://localhost:7253/catalog/{titleId}/reports
Content-Type: application/json 
Authorization: bearer 923892839283 (this is the who part)

{
  "description": "{big old description here}"
}


{ "id": "0193a1c4-…", "titleId": "0193a1b2-…", "reportedBy": "mary", "reportedAt": "2026-12-05T10:30:00Z",
  "description": "It crashes when I save", "vip": true }
*/