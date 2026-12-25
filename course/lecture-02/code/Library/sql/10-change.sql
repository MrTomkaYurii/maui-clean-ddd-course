UPDATE Loans SET ReturnedOn = '2027-02-01' WHERE Id = 2;
DELETE FROM Loans WHERE ReturnedOn < '2027-01-20';
SELECT Id, ReturnedOn FROM Loans;
