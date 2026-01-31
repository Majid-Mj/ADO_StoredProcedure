using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Data;
using ADO_StoredProcedure.Models;

namespace ADO_StoredProcedure.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class StudentsController : ControllerBase
    {
        private readonly string _connectionString;

        public StudentsController(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection");
        }

        //_________________GetAllStudents_____________________

        [HttpGet]
        public IActionResult GetAllStudent()
        {

           List<Student> students = new List<Student>();

            using SqlConnection con = new SqlConnection(_connectionString);

            using SqlCommand cmd = new SqlCommand("GetAllStudents" ,con);
            cmd.CommandType = CommandType.StoredProcedure;

            con.Open();
            using SqlDataReader reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                students.Add(new Student
                {
                    Id = Convert.ToInt32(reader["Id"]),
                    FirstName = reader["FirstName"].ToString(),
                    LastName = reader["LastName"].ToString(),
                    Age = Convert.ToInt32(reader["Age"])
                });
            }
            return Ok(students);
        }


        //____________________________GetStudent With Id______________________

        [HttpGet("{id}")]
        public IActionResult GetStudentById(int id)
        {
            using SqlConnection con = new SqlConnection(_connectionString);
            using SqlCommand cmd = new SqlCommand("GetStudentById", con);

            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.AddWithValue("@Id", id);

            con.Open();
            SqlDataReader reader = cmd.ExecuteReader();

            if(!reader.Read())
            {
                return NotFound("Student Not Found");
            }

            var Student = new
            {
                Id = reader["Id"],
                FirstName = reader["FirstName"],
                Age = reader["Age"]
            };
            return Ok(Student);
        }

        //___________________________Get Age ______________________

        [HttpGet("{id}/age")]
        public IActionResult GetAge(int id)
        {
            using SqlConnection con = new SqlConnection(_connectionString);
            using SqlCommand cmd = new SqlCommand("GetStudentAge", con);

            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.AddWithValue("@Id", id);

            SqlParameter ageParam = new SqlParameter("@Age", SqlDbType.Int)
            {
                Direction = ParameterDirection.Output
            };
            cmd.Parameters.Add(ageParam);

            con.Open();
            cmd.ExecuteNonQuery();

            if (ageParam.Value == DBNull.Value)
                return NotFound("Student not found");

            return Ok((int)ageParam.Value);
        }


        //_______________________ADD A Student___________________________

        [HttpPost]
        public IActionResult AddStudent(Student student)
        {
            using SqlConnection con = new SqlConnection(_connectionString);
            using SqlCommand cmd = new SqlCommand("sp_AddStudent", con);

            cmd.CommandType = CommandType.StoredProcedure;

            cmd.Parameters.AddWithValue("@FirstName", student.FirstName);
            cmd.Parameters.AddWithValue("@LastName", student.LastName);
            cmd.Parameters.AddWithValue("@Age" , student.Age);

            con.Open(); 
            cmd.ExecuteNonQuery ();

            return Ok("Student Added succesfully");
        }


        [HttpDelete("{id}")]
        public IActionResult DeleteStudent(int id)
        {
            SqlConnection con = new SqlConnection(_connectionString);
            using SqlCommand cmd = new SqlCommand("sp_DeleteStudent", con);

            cmd.CommandType = new CommandType();
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.AddWithValue("@Id", id);

            con.Open();
            cmd.ExecuteNonQuery ();
            return Ok("Student Deleted Succesfully");
                
        }


        //___________________Transaction________________________

        [HttpPost("transaction")]
        public IActionResult AddStudentWithAudit(Student student)
        {

            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            using SqlConnection con = new SqlConnection(_connectionString);

            con.Open();

             SqlTransaction transaction = con.BeginTransaction();

            try
            {
                using SqlCommand cmd = new SqlCommand(
                    "Insert into Students(FirstName, LastName, Age ) " +
                    "values (@FirstName, @LastName, @Age)", con, transaction);

                cmd.Parameters.AddWithValue("@FirstName", student.FirstName);
                cmd.Parameters.AddWithValue("@LastName", student.LastName);
                cmd.Parameters.AddWithValue("@Age", student.Age);
                cmd.ExecuteNonQuery();

                //command2

                using SqlCommand cmdAudit = new SqlCommand(
                        "INSERT INTO StudentAudit (StudentName, Action, ActionDate) " +
                        "VALUES (@StudentName, @Action, GETDATE())",con,transaction);


                cmdAudit.Parameters.AddWithValue("@StudentName", student.FirstName);
                cmdAudit.Parameters.AddWithValue("@Action", "INSERT");
                cmdAudit.ExecuteNonQuery();

                transaction.Commit();
                return Ok("Student Submitted Successfully");
            }
            catch
            {
                transaction.Rollback();
                //throw;
                return StatusCode(500, "Transaction failed");   
            }
        }


    }
}
