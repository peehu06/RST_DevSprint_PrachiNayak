# ExamSphere relational model

The diagram represents EF Core entities and current foreign keys. The initial migration has been generated, but not applied to PostgreSQL in this workspace.

```mermaid
erDiagram
  USERS {
    int Id PK
    string FullName
    string Email UK
    string PasswordHash
    string Role
    bool IsActive
    datetime CreatedAtUtc
  }
  SUBJECTS {
    int Id PK
    string Name
    string Description
    int OwnerUserId FK
    bool IsActive
  }
  QUESTIONS {
    int Id PK
    int SubjectId FK
    int CreatedByUserId FK
    string Text
    decimal Marks
    string Difficulty
    bool IsArchived
  }
  QUESTION_OPTIONS {
    int Id PK
    int QuestionId FK
    string Text
    int SortOrder
    bool IsCorrect
  }
  EXAMINATIONS {
    int Id PK
    int SubjectId FK
    int CreatedByUserId FK
    string Title
    decimal TotalMarks
    decimal PassingMarks
    datetime StartsAtUtc
    datetime EndsAtUtc
    int DurationMinutes
    bool IsPublished
  }
  EXAM_QUESTIONS {
    int Id PK
    int ExaminationId FK
    int QuestionId FK
    int SortOrder
  }
  EXAM_ASSIGNMENTS {
    int Id PK
    int ExaminationId FK
    int StudentId FK
    int AssignedByUserId FK
    bool IsActive
    datetime AssignedAtUtc
  }
  EXAM_ATTEMPTS {
    int Id PK
    int ExaminationId FK
    int StudentId FK
    datetime StartedAtUtc
    datetime DeadlineAtUtc
    datetime SubmittedAtUtc
    string Status
    string SubmissionMode
  }
  STUDENT_ANSWERS {
    int Id PK
    int ExamAttemptId FK
    int QuestionId FK
    int SelectedOptionId FK
    datetime UpdatedAtUtc
  }
  EXAM_RESULTS {
    int Id PK
    int ExamAttemptId FK
    decimal TotalMarks
    decimal ObtainedMarks
    decimal Percentage
    bool IsPassed
    bool IsPublished
  }
  EXAM_ACTIVITY_LOGS {
    int Id PK
    int ExamAttemptId FK
    string EventType
    datetime ReceivedAtUtc
    bool WarningShown
  }

  USERS ||--o{ SUBJECTS : owns
  USERS ||--o{ QUESTIONS : creates
  SUBJECTS ||--o{ QUESTIONS : contains
  SUBJECTS ||--o{ EXAMINATIONS : schedules
  USERS ||--o{ EXAMINATIONS : creates
  EXAMINATIONS ||--o{ EXAM_QUESTIONS : contains
  QUESTIONS ||--o{ EXAM_QUESTIONS : selected_for
  EXAMINATIONS ||--o{ EXAM_ASSIGNMENTS : assigns
  USERS ||--o{ EXAM_ASSIGNMENTS : student
  USERS ||--o{ EXAM_ASSIGNMENTS : assigned_by
  EXAMINATIONS ||--o{ EXAM_ATTEMPTS : receives
  USERS ||--o{ EXAM_ATTEMPTS : student
  EXAM_ATTEMPTS ||--o{ STUDENT_ANSWERS : saves
  QUESTIONS ||--o{ STUDENT_ANSWERS : answered
  QUESTION_OPTIONS o|--o{ STUDENT_ANSWERS : selected
  EXAM_ATTEMPTS ||--o| EXAM_RESULTS : calculates
  EXAM_ATTEMPTS ||--o{ EXAM_ACTIVITY_LOGS : records
```

## Important constraints

- `Users.Email` is unique.
- Subject name is unique per owner.
- Question option sort order is unique per question; a filtered unique index permits only one `IsCorrect = true` option per question. Service validation additionally requires exactly four distinct options and exactly one correct option.
- Exam question membership and order are each unique within an exam.
- Assignment is unique per exam/student; attempt is unique per exam/student.
- Answer is unique per attempt/question; result is unique per attempt.
- Examination end must be after start. Passing marks must be non-negative and no greater than total marks.
- Foreign-key delete behaviors protect published/attempt history; questions use soft archive.
