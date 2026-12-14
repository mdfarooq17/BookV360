using Npgsql;
using BookV360.Models;
namespace BookV360.Data;
public class SqlRepository(NpgsqlDataSource ds){
public async Task<List<Dictionary<string,object?>>> Query(string sql,params object[] args){await using var c=ds.CreateCommand(sql);foreach(var a in args)c.Parameters.AddWithValue(a);await using var r=await c.ExecuteReaderAsync();var list=new List<Dictionary<string,object?>>();while(await r.ReadAsync()){var row=new Dictionary<string,object?>();for(int i=0;i<r.FieldCount;i++)row[r.GetName(i)]=r.IsDBNull(i)?null:r.GetValue(i);list.Add(row);}return list;}
public async Task Exec(string sql,params object[] args){await using var c=ds.CreateCommand(sql);foreach(var a in args)c.Parameters.AddWithValue(a);await c.ExecuteNonQueryAsync();}
public ValueTask<NpgsqlConnection> OpenConnectionAsync()=>ds.OpenConnectionAsync();

 public async Task<EventPage> EventsAsync(EventQuery query)
 {
  var page=Math.Max(1,query.Page);var pageSize=Math.Clamp(query.PageSize,1,50);var filters=new List<string>{"enabled","ends>now()"};var args=new List<object>();
  if(!string.IsNullOrWhiteSpace(query.Search)){filters.Add("(title ILIKE $"+(args.Count+1)+" OR tournament ILIKE $"+(args.Count+1)+" OR venue ILIKE $"+(args.Count+1)+")");args.Add("%"+query.Search.Trim()+"%");}
  if(!string.IsNullOrWhiteSpace(query.Sport)){filters.Add("sport=$"+(args.Count+1));args.Add(query.Sport.Trim());}
  if(!string.IsNullOrWhiteSpace(query.Country)){filters.Add("country=$"+(args.Count+1));args.Add(query.Country.Trim());}
  if(!string.IsNullOrWhiteSpace(query.City)){filters.Add("city=$"+(args.Count+1));args.Add(query.City.Trim());}
  if(query.Date is not null){filters.Add("starts::date=$"+(args.Count+1));args.Add(query.Date.Value);}
  var where=string.Join(" AND ",filters);var total=Convert.ToInt32(await Scalar($"SELECT count(*) FROM events WHERE {where}",args.ToArray()));
  args.Add((page-1)*pageSize);args.Add(pageSize);var rows=await Query($"SELECT events.*, (SELECT count(*) FROM tickets WHERE event_id=events.id AND active) AS booked FROM events WHERE {where} ORDER BY starts OFFSET ${args.Count-1} LIMIT ${args.Count}",args.ToArray());
  return new EventPage(rows,page,pageSize,total==0?0:(int)Math.Ceiling(total/(double)pageSize),total);
 }
 public Task<List<Dictionary<string,object?>>> EventsAsync(params object[] args)=>Query("SELECT * FROM events WHERE enabled AND ends>now() ORDER BY starts",args);
public Task<List<Dictionary<string,object?>>> EventAsync(params object[] args)=>Query("SELECT * FROM events WHERE id=$1 AND enabled AND ends>now()",args);
public Task<List<Dictionary<string,object?>>> OccupiedAsync(params object[] args)=>Query("SELECT seat_id FROM tickets WHERE event_id=$1 AND active",args);
public Task<List<Dictionary<string,object?>>> BannersAsync(params object[] args)=>Query("SELECT * FROM banners",args);
public Task<List<Dictionary<string,object?>>> PaymentAsync(params object[] args)=>Query("SELECT value FROM settings WHERE key='payment'",args);
 public Task<List<Dictionary<string,object?>>> MyBookingsAsync(params object[] args)=>Query("SELECT b.id,b.status,b.total,b.reference,b.created,b.payment_status,b.booking_number,b.customer_name,b.customer_phone,b.customer_email,e.title,e.venue,e.city,e.country,e.starts, (SELECT json_agg(json_build_object('seat',t.label,'price',t.price,'ticket_number',t.ticket_number,'verification_code',t.verification_code,'status',t.status))::text FROM tickets t WHERE t.booking_id=b.id) AS seats FROM bookings b JOIN events e ON e.id=b.event_id WHERE user_id=$1 ORDER BY created DESC",args);
public Task<List<Dictionary<string,object?>>> MyRequestsAsync(string userId)=>Query("SELECT id,message,status FROM requests WHERE user_id=$1",userId);
public Task RequestChangeAsync(params object[] args)=>Exec("INSERT INTO requests(id,user_id,message) VALUES($1,$2,$3)",args);
public Task<List<Dictionary<string,object?>>> AdminEventsAsync(params object[] args)=>Query("SELECT * FROM events ORDER BY starts DESC",args);
 public Task SaveEventAsync(params object[] args)=>Exec("INSERT INTO events(id,title,venue,sport,city,country,tournament,image,starts,ends,prices,enabled) VALUES($1,$2,$3,$4,$5,$6,$7,$8,$9,$10,$11,$12) ON CONFLICT(id) DO UPDATE SET title=excluded.title,venue=excluded.venue,sport=excluded.sport,city=excluded.city,country=excluded.country,tournament=excluded.tournament,image=excluded.image,starts=excluded.starts,ends=excluded.ends,prices=excluded.prices,enabled=excluded.enabled",args);
 public Task<List<Dictionary<string,object?>>> AdminBookingsAsync(params object[] args)=>Query("SELECT b.*,e.title,e.venue,e.starts FROM bookings b JOIN events e ON e.id=b.event_id ORDER BY created DESC",args);
 public Task DecideBookingAsync(params object[] args)=>Exec("WITH changed AS (UPDATE bookings SET status=$2,payment_status=$2 WHERE id=$1 AND status='Pending' RETURNING id,booking_number) UPDATE tickets SET active=($2='Approved'),status=$2,issued=CASE WHEN $2='Approved' THEN now() ELSE NULL END,ticket_number=CASE WHEN $2='Approved' THEN (SELECT booking_number FROM changed) || '-' || seat_id::text ELSE NULL END,verification_code=CASE WHEN $2='Approved' THEN gen_random_uuid()::text ELSE NULL END WHERE booking_id IN (SELECT id FROM changed)",args);
 public Task<List<Dictionary<string,object?>>> VerifyTicketAsync(params object[] args)=>Query("SELECT b.booking_number,b.status,b.customer_name,b.customer_phone,b.customer_email,b.total,e.title,e.venue,e.city,e.country,e.starts, (SELECT json_agg(json_build_object('seat',t.label,'price',t.price,'ticket_number',t.ticket_number,'status',t.status))::text FROM tickets t WHERE t.booking_id=b.id AND t.active) AS seats FROM bookings b JOIN events e ON e.id=b.event_id WHERE b.booking_number=$1",args);
public Task DecideBookingAsyncAudit(params object[] args)=>Exec("INSERT INTO audit(actor,action) VALUES($1,$2)",args);
public Task<List<Dictionary<string,object?>>> UsersAsync(params object[] args)=>Query("SELECT \"Id\",\"Email\",\"UserName\",\"PhoneNumber\" FROM \"AspNetUsers\"",args);
public Task<List<Dictionary<string,object?>>> RequestsAsync(params object[] args)=>Query("SELECT * FROM requests",args);
public Task SavePaymentAsync(params object[] args)=>Exec("INSERT INTO settings VALUES('payment',$1) ON CONFLICT(key) DO UPDATE SET value=excluded.value",args);
public Task SaveBannerAsync(params object[] args)=>Exec("INSERT INTO banners VALUES($1,$2,$3)",args);
 public Task SubmitPaymentAsync(params object[] args)=>Exec("INSERT INTO payments(id,booking_id,method,reference,proof) SELECT $1,id,$3,$4,$5 FROM bookings WHERE id=$2 AND user_id=$6 AND status='Pending' ON CONFLICT(booking_id,reference) DO NOTHING",args);
 private async Task<object?> Scalar(string sql,params object[] args){await using var c=ds.CreateCommand(sql);foreach(var a in args)c.Parameters.AddWithValue(a);return await c.ExecuteScalarAsync();}
}