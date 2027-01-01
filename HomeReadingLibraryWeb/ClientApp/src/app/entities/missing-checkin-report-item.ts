export interface MissingCheckinReportItem {
  studentFirstName: string;
  studentLastName: string;
  studentBarCode: string;
  teacherName: string;
  grade: string;
  bookTitle: string;
  bookCopyBarCode: string;
  readingLevel: string;
  boxNumber: string;
  checkedOutDate: string;
  possibleVolunteer: string | null;
}
