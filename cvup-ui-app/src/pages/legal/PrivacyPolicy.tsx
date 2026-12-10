import { Link } from "react-router-dom";
import { LegalPage } from "../../components/public/LegalPage";
import { LEGAL_CONTACT_EMAIL } from "../../constants/LegalConsts";

export const PrivacyPolicy = () => {
  return (
    <LegalPage title="Privacy Policy">
      <p>
        CvUp ("CvUp", "we", "us") is a recruiting and CV management application. This
        policy explains what information CvUp collects, how it is used, stored and shared,
        and the choices you have. It applies to the CvUp web application and to the data
        CvUp receives from Google when you connect your Google Calendar.
      </p>

      <h2>1. Information we collect</h2>
      <h3>Account information</h3>
      <p>
        When you or your organization register, we collect your name, email address and
        password. Passwords are stored only as a one-way hash.
      </p>
      <h3>Recruiting data</h3>
      <p>
        Recruiters using CvUp upload and manage recruiting information: candidates' CVs and
        contact details, positions, customers and their contacts, notes, and interview
        details (date, time, location and participants). This data belongs to the
        organization that entered it, and CvUp processes it on that organization's behalf.
      </p>
      <h3>Information from Google (only if you connect Google Calendar)</h3>
      <p>
        Connecting Google Calendar is optional. If you choose to connect, you sign in with
        Google and grant CvUp these permissions:
      </p>
      <ul>
        <li>
          <strong>Your email address</strong> (<code>openid</code>, <code>email</code>), to
          show you which Google account is connected.
        </li>
        <li>
          <strong>Your calendar events</strong> (<code>calendar.events</code>), to create,
          update and delete the interview events you schedule in CvUp.
        </li>
      </ul>
      <p>
        Google gives CvUp a token that lets it perform these actions on your behalf. CvUp
        does not read, list or analyze the other events in your calendar, and does not
        access your contacts, email or files through this connection.
      </p>
      <h3>Technical information</h3>
      <p>
        Your browser stores your login session tokens in its local storage so you stay
        signed in. CvUp does not use advertising or tracking cookies, and does not use
        third-party analytics.
      </p>

      <h2>2. How we use information</h2>
      <ul>
        <li>To provide CvUp: storing, searching and organizing CVs, candidates and positions.</li>
        <li>
          To schedule interviews: sending invitations by email and, if you connected Google
          Calendar, adding, updating or removing the interview event in your calendar when you
          schedule, change or cancel an interview.
        </li>
        <li>
          To analyze and search CVs: CV text may be processed by a third-party AI service
          provider to extract skills and match candidates to positions.
        </li>
        <li>To sign you in, secure your account, and send account emails such as password resets.</li>
      </ul>

      <h2>3. Google user data</h2>
      <p>
        CvUp's use and transfer to any other app of information received from Google APIs
        will adhere to the{" "}
        <a
          href="https://developers.google.com/terms/api-services-user-data-policy"
          target="_blank"
          rel="noopener noreferrer"
        >
          Google API Services User Data Policy
        </a>
        , including the Limited Use requirements. In particular:
      </p>
      <ul>
        <li>
          Google user data is used only to provide the calendar feature described above, which
          you can see in the app.
        </li>
        <li>It is not sold, and it is not used or shared for advertising.</li>
        <li>
          It is not sent to AI services and is not used to develop, improve or train any AI or
          machine learning model.
        </li>
        <li>
          It is not transferred to anyone, except as needed to provide the feature, to comply
          with the law, or as part of a merger or acquisition with your notice.
        </li>
        <li>
          No person reads it, unless you ask us to for support, it is needed for security
          purposes such as investigating abuse, or the law requires it.
        </li>
      </ul>

      <h2>4. How we store and protect information</h2>
      <p>
        Data is stored in databases and on servers controlled by CvUp, and is sent over
        encrypted (HTTPS) connections. Each organization's data is kept separate and is
        available only to its own users. The Google token is stored encrypted, and only the
        connected account's email address is stored with it. Backups of the database and of
        CV files are kept in cloud storage with restricted access.
      </p>

      <h2>5. How we share information</h2>
      <p>We do not sell personal information. We share it only:</p>
      <ul>
        <li>
          With service providers that help run CvUp, such as hosting, email delivery, backup
          storage and AI text analysis of CVs, only as needed to provide the service.
        </li>
        <li>When you choose to, for example when you send an interview invitation to participants.</li>
        <li>When required by law, or to protect the rights and safety of CvUp and its users.</li>
      </ul>

      <h2>6. Retention and deletion</h2>
      <ul>
        <li>
          Account and recruiting data is kept while the organization's account is active. To
          delete an account or specific data, contact us at the address below.
        </li>
        <li>
          You can disconnect Google Calendar at any time from the interview scheduling form.
          Disconnecting revokes CvUp's access at Google and deletes the stored token and email
          address. Events already added stay in your calendar, since they are yours. You can
          also remove CvUp's access from your{" "}
          <a href="https://myaccount.google.com/permissions" target="_blank" rel="noopener noreferrer">
            Google Account permissions
          </a>
          .
        </li>
      </ul>

      <h2>7. Your rights</h2>
      <p>
        You can ask to access, correct or delete your personal information. Candidates whose
        data was entered by a recruiter can contact that recruiter or us. We will answer
        within a reasonable time, as required by applicable law.
      </p>

      <h2>8. Children</h2>
      <p>CvUp is a business tool and is not intended for anyone under 16.</p>

      <h2>9. Changes to this policy</h2>
      <p>
        We may update this policy. The date at the top shows the latest version. If a change
        affects how Google user data is used, we will ask for your consent again.
      </p>

      <h2>10. Contact</h2>
      <p>
        Questions or requests about privacy: <a href={`mailto:${LEGAL_CONTACT_EMAIL}`}>{LEGAL_CONTACT_EMAIL}</a>.
        See also our <Link to="/terms">Terms of Service</Link>.
      </p>
    </LegalPage>
  );
};
