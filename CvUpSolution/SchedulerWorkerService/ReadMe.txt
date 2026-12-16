



 
 1) *** create new windows service ****
 --------------------------------------
	 1. publish this project to folder C:\github\CvUp\CvUpSolution\SchedulerWorkerService\bin\Release\net10.0\
	 2. open Command Prompt (in administration mode) and run the following command
	 3. sc.exe create "a Cvs Scheduler Service" binPath="C:\gitHub\CvUp\CvUpSolution\SchedulerWorkerService\bin\Release\net10.0\publish\SchedulerWorkerService.exe"
 

 2) *** update service ***
 -------------------------
	 1. stop service
	 2. publish CvsWorkerService
	 3. start service



 *** service commands ****
 sc.exe start "a Cvs Scheduler Service"

 sc.exe stop  "a Cvs Scheduler Service"

 sc.exe delete  "a Cvs Scheduler Service"


 3) *** DB backup report ***
 ---------------------------
	 1. In the .env of this service set BACKUP_REPORT_EMAIL to the address that gets the report. Without it the report
		goes to the first active Admin in the users table. It is always sent from the mail account of that Admin
		(users.mail_username and mail_password), so no password is needed in the .env.
	 2. An email is sent after every backup (1:00 AM): OK, CHECK (much smaller than the previous one) or FAILED.
	 3. No email in the morning means that the service or the computer is down, or that the email could not be sent:
		look in the Event Viewer, source "CvUp".
	 4. After a failure the job tries again every hour until 4:00 AM.
