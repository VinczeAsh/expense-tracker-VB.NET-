Imports System

Imports System.IO
Imports System.Globalization

Module Module1

    ' -----------------------------
    ' Storage
    ' -----------------------------
    Private expenses As New List(Of Expense)()
    Private nextId As Integer = 1

    ' CSV file saved in same folder as the program
    Private ReadOnly filePath As String = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "expenses.csv")

    ' Fixed categories
    Private ReadOnly categories As String() = {"Food", "Transport", "Bills", "Shopping", "School", "Health", "Entertainment", "Other"}

    Sub Main()
        LoadFromFile()

        While True
            Console.WriteLine("=======================================")
            Console.WriteLine("         EXPENSE TRACKER               ")
            Console.WriteLine("=======================================")
            Console.WriteLine("1) Add Expense")
            Console.WriteLine("2) View All Expenses")
            Console.WriteLine("3) Edit Expense (by ID)")
            Console.WriteLine("4) Delete Expense (by ID)")
            Console.WriteLine("5) Filter by Month (yyyy-MM)")
            Console.WriteLine("6) Search by Description Keyword")
            Console.WriteLine("7) Reports (Totals / Top Category / Biggest)")
            Console.WriteLine("8) Save")
            Console.WriteLine("9) Exit")
            Console.Write("Choose option: ")

            Dim choice As String = Console.ReadLine()
            Console.WriteLine()

            Select Case choice
                Case "1"
                    AddExpense()
                Case "2"
                    ViewExpenses(expenses)
                Case "3"
                    EditExpense()
                Case "4"
                    DeleteExpense()
                Case "5"
                    FilterByMonth()
                Case "6"
                    SearchByKeyword()
                Case "7"
                    ShowReports()
                Case "8"
                    SaveToFile()
                Case "9"
                    SaveToFile()
                    Console.WriteLine("Goodbye!")
                    Exit While
                Case Else
                    Console.WriteLine("Invalid option.")
            End Select

            Console.WriteLine()
        End While
    End Sub

    ' -----------------------------
    ' MENU FEATURES
    ' -----------------------------

    Private Sub AddExpense()
        Dim dateValue As Date = ReadDate("Enter date (yyyy-MM-dd): ")

        Dim category As String = ReadCategory()

        Console.Write("Enter description: ")
        Dim description As String = ReadNonEmptyString()

        Dim amount As Decimal = ReadAmount("Enter amount: ")

        Dim exp As New Expense(nextId, dateValue, category, description, amount)
        expenses.Add(exp)
        nextId += 1

        Console.WriteLine($"Added expense with ID {exp.Id}.")
    End Sub

    Private Sub EditExpense()
        If expenses.Count = 0 Then
            Console.WriteLine("No expenses to edit.")
            Return
        End If

        Dim id As Integer = ReadInt("Enter ID to edit: ")
        Dim exp As Expense = FindExpenseById(id)

        If exp Is Nothing Then
            Console.WriteLine("ID not found.")
            Return
        End If

        Console.WriteLine("Current values:")
        PrintExpense(exp)
        Console.WriteLine()

        Console.WriteLine("Press ENTER to keep existing value.")

        ' Date
        Dim newDate As Date = exp.DateValue
        Console.Write($"New date (yyyy-MM-dd) [{exp.DateValue:yyyy-MM-dd}]: ")
        Dim dateInput As String = Console.ReadLine().Trim()
        If dateInput <> "" Then
            Dim parsed As Date
            If Date.TryParseExact(dateInput, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, parsed) Then
                newDate = parsed
            Else
                Console.WriteLine("Invalid date. Keeping old date.")
            End If
        End If

        ' Category
        Dim newCategory As String = exp.Category
        Console.WriteLine($"New category [{exp.Category}]: (type number or press ENTER)")
        PrintCategories()
        Console.Write("Choice: ")
        Dim catInput As String = Console.ReadLine().Trim()
        If catInput <> "" Then
            Dim catIndex As Integer
            If Integer.TryParse(catInput, catIndex) AndAlso catIndex >= 1 AndAlso catIndex <= categories.Length Then
                newCategory = categories(catIndex - 1)
            Else
                Console.WriteLine("Invalid category choice. Keeping old category.")
            End If
        End If

        ' Description
        Dim newDescription As String = exp.Description
        Console.Write($"New description [{exp.Description}]: ")
        Dim descInput As String = Console.ReadLine()
        If descInput IsNot Nothing Then
            descInput = descInput.Trim()
            If descInput <> "" Then newDescription = descInput
        End If

        ' Amount
        Dim newAmount As Decimal = exp.Amount
        Console.Write($"New amount [{exp.Amount:0.00}]: ")
        Dim amtInput As String = Console.ReadLine().Trim()
        If amtInput <> "" Then
            Dim parsedAmt As Decimal
            If Decimal.TryParse(amtInput, NumberStyles.Number, CultureInfo.InvariantCulture, parsedAmt) OrElse
               Decimal.TryParse(amtInput, NumberStyles.Number, CultureInfo.CurrentCulture, parsedAmt) Then
                If parsedAmt > 0D Then
                    newAmount = parsedAmt
                Else
                    Console.WriteLine("Amount must be > 0. Keeping old amount.")
                End If
            Else
                Console.WriteLine("Invalid amount. Keeping old amount.")
            End If
        End If

        ' Apply changes
        exp.DateValue = newDate
        exp.Category = newCategory
        exp.Description = newDescription
        exp.Amount = newAmount

        Console.WriteLine("Expense updated.")
    End Sub

    Private Sub DeleteExpense()
        If expenses.Count = 0 Then
            Console.WriteLine("No expenses to delete.")
            Return
        End If

        Dim id As Integer = ReadInt("Enter ID to delete: ")
        Dim exp As Expense = FindExpenseById(id)

        If exp Is Nothing Then
            Console.WriteLine("ID not found.")
            Return
        End If

        PrintExpense(exp)
        Console.Write("Are you sure you want to delete this? (y/n): ")
        Dim confirm As String = Console.ReadLine().Trim().ToLowerInvariant()

        If confirm = "y" OrElse confirm = "yes" Then
            expenses.Remove(exp)
            Console.WriteLine("Deleted.")
        Else
            Console.WriteLine("Cancelled.")
        End If
    End Sub

    Private Sub FilterByMonth()
        If expenses.Count = 0 Then
            Console.WriteLine("No expenses recorded.")
            Return
        End If

        Console.Write("Enter month (yyyy-MM): ")
        Dim input As String = Console.ReadLine().Trim()

        Dim monthStart As Date
        If Not Date.TryParseExact(input & "-01", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, monthStart) Then
            Console.WriteLine("Invalid month format. Use yyyy-MM (e.g., 2026-02).")
            Return
        End If

        Dim monthEnd As Date = monthStart.AddMonths(1)

        Dim filtered = expenses.Where(Function(x) x.DateValue >= monthStart AndAlso x.DateValue < monthEnd).ToList()

        Console.WriteLine($"Expenses for {input}:")
        ViewExpenses(filtered)

        Dim total As Decimal = filtered.Sum(Function(x) x.Amount)
        Console.WriteLine($"Month total: {total:0.00}")
    End Sub

    Private Sub SearchByKeyword()
        If expenses.Count = 0 Then
            Console.WriteLine("No expenses recorded.")
            Return
        End If

        Console.Write("Enter keyword to search in description: ")
        Dim keyword As String = Console.ReadLine().Trim()

        If keyword = "" Then
            Console.WriteLine("Keyword cannot be empty.")
            Return
        End If

        Dim results = expenses.Where(Function(x) x.Description.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0).ToList()

        Console.WriteLine($"Search results for '{keyword}':")
        ViewExpenses(results)
    End Sub

    Private Sub ShowReports()
        If expenses.Count = 0 Then
            Console.WriteLine("No expenses recorded.")
            Return
        End If

        Dim total As Decimal = expenses.Sum(Function(x) x.Amount)
        Dim avg As Decimal = If(expenses.Count > 0, total / expenses.Count, 0D)

        Dim biggest As Expense = expenses.OrderByDescending(Function(x) x.Amount).First()

        ' Totals by category
        Dim byCat As New Dictionary(Of String, Decimal)(StringComparer.OrdinalIgnoreCase)
        For Each exp In expenses
            If Not byCat.ContainsKey(exp.Category) Then byCat(exp.Category) = 0D
            byCat(exp.Category) += exp.Amount
        Next

        Dim topCat = byCat.OrderByDescending(Function(kvp) kvp.Value).First()

        Console.WriteLine("========== REPORTS ==========")
        Console.WriteLine($"Total expenses: {total:0.00}")
        Console.WriteLine($"Number of entries: {expenses.Count}")
        Console.WriteLine($"Average expense: {avg:0.00}")
        Console.WriteLine()
        Console.WriteLine($"Biggest expense: ID {biggest.Id} | {biggest.DateValue:yyyy-MM-dd} | {biggest.Category} | {biggest.Description} | {biggest.Amount:0.00}")
        Console.WriteLine()
        Console.WriteLine($"Top category: {topCat.Key} ({topCat.Value:0.00})")
        Console.WriteLine()
        Console.WriteLine("Totals by category:")
        For Each kvp In byCat.OrderByDescending(Function(k) k.Value)
            Console.WriteLine($"- {kvp.Key}: {kvp.Value:0.00}")
        Next
        Console.WriteLine("=============================")
    End Sub

    Private Sub ViewExpenses(listToShow As List(Of Expense))
        If listToShow Is Nothing OrElse listToShow.Count = 0 Then
            Console.WriteLine("No expenses to show.")
            Return
        End If

        Console.WriteLine("ID | Date       | Category       | Description                | Amount")
        Console.WriteLine("--------------------------------------------------------------------------")

        For Each exp In listToShow.OrderBy(Function(x) x.DateValue).ThenBy(Function(x) x.Id)
            Console.WriteLine($"{exp.Id,2} | {exp.DateValue:yyyy-MM-dd} | {PadRight(exp.Category, 13)} | {PadRight(TrimTo(exp.Description, 25), 25)} | {exp.Amount,8:0.00}")
        Next
    End Sub




    Private Sub SaveToFile()
        Try
            Using writer As New StreamWriter(filePath, False)

                writer.WriteLine("Id,Date,Category,Description,Amount")

                For Each exp In expenses

                    Dim line As String =
                        $"{exp.Id}," &
                        $"{exp.DateValue:yyyy-MM-dd}," &
                        $"{EscapeCsv(exp.Category)}," &
                        $"{EscapeCsv(exp.Description)}," &
                        $"{exp.Amount.ToString("0.00", CultureInfo.InvariantCulture)}"

                    writer.WriteLine(line)
                Next
            End Using

            Console.WriteLine($"Saved to {filePath}")
        Catch ex As Exception
            Console.WriteLine("Save failed: " & ex.Message)
        End Try
    End Sub

    Private Sub LoadFromFile()
        If Not File.Exists(filePath) Then
            ' Nothing to load
            Return
        End If

        Try
            expenses.Clear()
            nextId = 1

            Using reader As New StreamReader(filePath)
                Dim first As Boolean = True

                While Not reader.EndOfStream
                    Dim line As String = reader.ReadLine()
                    If line Is Nothing Then Continue While
                    line = line.Trim()
                    If line = "" Then Continue While


                    If first AndAlso line.StartsWith("Id,", StringComparison.OrdinalIgnoreCase) Then
                        first = False
                        Continue While
                    End If
                    first = False

                    Dim parts As List(Of String) = ParseCsvLine(line)
                    If parts.Count < 5 Then Continue While

                    Dim id As Integer
                    If Not Integer.TryParse(parts(0), id) Then Continue While

                    Dim d As Date
                    If Not Date.TryParseExact(parts(1), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, d) Then Continue While

                    Dim cat As String = parts(2)
                    Dim desc As String = parts(3)

                    Dim amt As Decimal
                    If Not Decimal.TryParse(parts(4), NumberStyles.Number, CultureInfo.InvariantCulture, amt) Then Continue While

                    expenses.Add(New Expense(id, d, cat, desc, amt))
                    nextId = Math.Max(nextId, id + 1)
                End While
            End Using

            If expenses.Count > 0 Then
                Console.WriteLine($"Loaded {expenses.Count} expense(s) from {filePath}")
            End If
        Catch ex As Exception
            Console.WriteLine("Load failed: " & ex.Message)
        End Try
    End Sub




    Private Function ReadDate(prompt As String) As Date
        While True
            Console.Write(prompt)
            Dim input As String = Console.ReadLine().Trim()

            Dim d As Date
            If Date.TryParseExact(input, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, d) Then
                Return d
            End If

            Console.WriteLine("Invalid date. Use format yyyy-MM-dd (e.g., 2026-02-19).")
        End While
    End Function

    Private Function ReadCategory() As String
        Console.WriteLine("Choose category:")
        PrintCategories()

        While True
            Console.Write("Enter category number: ")
            Dim input As String = Console.ReadLine().Trim()

            Dim idx As Integer
            If Integer.TryParse(input, idx) AndAlso idx >= 1 AndAlso idx <= categories.Length Then
                Return categories(idx - 1)
            End If

            Console.WriteLine("Invalid choice. Try again.")
        End While
    End Function

    Private Sub PrintCategories()
        For i As Integer = 0 To categories.Length - 1
            Console.WriteLine($"{i + 1}) {categories(i)}")
        Next
    End Sub

    Private Function ReadAmount(prompt As String) As Decimal
        While True
            Console.Write(prompt)
            Dim input As String = Console.ReadLine().Trim()

            Dim amount As Decimal
            If Decimal.TryParse(input, NumberStyles.Number, CultureInfo.InvariantCulture, amount) OrElse
               Decimal.TryParse(input, NumberStyles.Number, CultureInfo.CurrentCulture, amount) Then
                If amount > 0D Then Return amount
            End If

            Console.WriteLine("Invalid amount. Enter a number > 0 (e.g., 150 or 125.50).")
        End While
    End Function

    Private Function ReadInt(prompt As String) As Integer
        While True
            Console.Write(prompt)
            Dim input As String = Console.ReadLine().Trim()

            Dim value As Integer
            If Integer.TryParse(input, value) Then
                Return value
            End If

            Console.WriteLine("Invalid number. Try again.")
        End While
    End Function

    Private Function ReadNonEmptyString() As String
        While True
            Dim input As String = Console.ReadLine()
            If input Is Nothing Then input = ""
            input = input.Trim()
            If input <> "" Then Return input
            Console.Write("Cannot be empty. Try again: ")
        End While
    End Function

    Private Function FindExpenseById(id As Integer) As Expense
        Return expenses.FirstOrDefault(Function(x) x.Id = id)
    End Function





    Private Sub PrintExpense(exp As Expense)
        Console.WriteLine($"ID {exp.Id} | {exp.DateValue:yyyy-MM-dd} | {exp.Category} | {exp.Description} | {exp.Amount:0.00}")
    End Sub

    Private Function TrimTo(s As String, maxLen As Integer) As String
        If s Is Nothing Then Return ""
        If s.Length <= maxLen Then Return s
        Return s.Substring(0, maxLen - 3) & "..."
    End Function

    Private Function PadRight(s As String, width As Integer) As String
        If s Is Nothing Then s = ""
        If s.Length >= width Then Return s.Substring(0, width)
        Return s.PadRight(width)
    End Function





    Private Function EscapeCsv(value As String) As String
        If value Is Nothing Then Return ""
        Dim needsQuotes As Boolean = value.Contains(",") OrElse value.Contains("""") OrElse value.Contains(vbCr) OrElse value.Contains(vbLf)
        If value.Contains("""") Then value = value.Replace("""", """""")
        If needsQuotes Then value = """" & value & """"
        Return value
    End Function

    Private Function ParseCsvLine(line As String) As List(Of String)
        Dim result As New List(Of String)()
        Dim current As String = ""
        Dim inQuotes As Boolean = False
        Dim i As Integer = 0

        While i < line.Length
            Dim c As Char = line(i)

            If inQuotes Then
                If c = """"c Then
                    If i + 1 < line.Length AndAlso line(i + 1) = """"c Then
                        current &= """"c
                        i += 1
                    Else
                        inQuotes = False
                    End If
                Else
                    current &= c
                End If
            Else
                If c = ","c Then
                    result.Add(current)
                    current = ""
                ElseIf c = """"c Then
                    inQuotes = True
                Else
                    current &= c
                End If
            End If

            i += 1
        End While

        result.Add(current)
        Return result
    End Function

End Module


Public Class Expense
    Public Property Id As Integer
    Public Property DateValue As Date
    Public Property Category As String
    Public Property Description As String
    Public Property Amount As Decimal

    Public Sub New(id As Integer, dateValue As Date, category As String, description As String, amount As Decimal)
        Me.Id = id
        Me.DateValue = dateValue
        Me.Category = category
        Me.Description = description
        Me.Amount = amount
    End Sub
End Class
