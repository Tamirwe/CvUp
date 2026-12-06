
Update DataModelLibrary from data base

1. git commit and push 
2. make sure solution compile successfully
3. set ""DataModelsLibrary"" as startup project
4. open package manager console and select default project "DataModelsLibrary" from the drop down 
5. run the command - (for convinyency, copy,  COMMAND_FOR_UPDATE_DB_MODEL , from CvUpAPI\.env)
   (use the DB_CONNECTION_STRING value from CvUpAPI\.env in place of <connection string>)
Scaffold-DbContext "<connection string>" Npgsql.EntityFrameworkCore.PostgreSQL -OutputDir DBModels -Namespace Database.models -UseDatabaseNames -NoOnConfiguring -Force -Project DataModelsLibrary
   (-NoOnConfiguring keeps the connection string out of the generated DBModels\cvupdbContext.cs;
    Models\Context.cs supplies OnConfiguring)

6. set CvUpApi as startup project
7. build






Old Command
	Scaffold-DbContext "server=localhost;port=3306;user=root;password=<password>;database=cvup00001" Pomelo.EntityFrameworkCore.MySql -OutputDir DBModels -namespace Database.models -UseDatabaseNames -f 


