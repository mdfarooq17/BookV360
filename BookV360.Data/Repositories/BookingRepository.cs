using Npgsql;
namespace BookV360.Data;
public static class BookingRepository {
public static NpgsqlCommand LockEvent(NpgsqlConnection conn,NpgsqlTransaction tx,params object[] args)=>Command(conn,tx,"SELECT prices FROM events WHERE id=$1 AND enabled AND starts>now() FOR UPDATE",args);
public static NpgsqlCommand CountTickets(NpgsqlConnection conn,NpgsqlTransaction tx,params object[] args)=>Command(conn,tx,"SELECT count(*) FROM tickets t JOIN bookings b ON b.id=t.booking_id WHERE t.event_id=$1 AND t.active AND b.user_id=$2",args);
 public static NpgsqlCommand InsertBooking(NpgsqlConnection conn,NpgsqlTransaction tx,params object[] args)=>Command(conn,tx,"INSERT INTO bookings(id,event_id,user_id,status,reference,proof,total,booking_number,customer_name,customer_phone,customer_email) VALUES($1,$2,$3,'Pending',$4,$5,$6,$7,$8,$9,$10)",args);
public static NpgsqlCommand InsertTicket(NpgsqlConnection conn,NpgsqlTransaction tx,params object[] args)=>Command(conn,tx,"INSERT INTO tickets(booking_id,event_id,seat_id,label,price) VALUES($1,$2,$3,$4,$5)",args);
private static NpgsqlCommand Command(NpgsqlConnection conn,NpgsqlTransaction tx,string sql,object[] args){var c=new NpgsqlCommand(sql,conn,tx);foreach(var a in args)c.Parameters.AddWithValue(a);return c;}
}