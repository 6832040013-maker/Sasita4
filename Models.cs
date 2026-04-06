using System;
using System.Collections.Generic;

namespace BankSystem.Models
{
    public interface ITransaction
    {
        void Execute(decimal amount);
    }

    public abstract class Account : ITransaction
    {
        public string AccountNumber { get; set; }
        public decimal Balance { get; protected set; }

        public abstract void Withdraw(decimal amount);

        // นำ Execute มาใช้สำหรับการ ฝากเงิน (Deposit) ในฐานะ ITransaction
        public virtual void Execute(decimal amount)
        {
            if (amount <= 0) throw new ArgumentException("จำนวนเงินฝากต้องมากกว่าศูนย์");
            Balance += amount;
            TransactionHistory.Add(new TransactionRecord(AccountNumber, "Deposit", amount, Balance));
        }
    }

    public class SavingAccount : Account
    {
        public SavingAccount(string accountNumber, decimal initialBalance = 0)
        {
            AccountNumber = accountNumber;
            Balance = initialBalance;
        }

        public override void Withdraw(decimal amount)
        {
            if (amount <= 0) throw new ArgumentException("จำนวนเงินถอนต้องมากกว่าศูนย์");
            
            if (Balance >= amount)
            {
                Balance -= amount;
                TransactionHistory.Add(new TransactionRecord(AccountNumber, "Withdraw", amount, Balance));
            }
            else
            {
                // เงื่อนไข: บัญชีออมทรัพย์ห้ามติดลบ
                throw new InvalidOperationException("ยอดเงินในบัญชีไม่เพียงพอ (ห้ามยอดติดลบ)");
            }
        }
    }

    public class FixedAccount : Account
    {
        public int WithdrawCount { get; private set; }
        private const int MaxFreeWithdrawals = 2;
        private const decimal Fee = 50.0m;

        public FixedAccount(string accountNumber, decimal initialBalance = 0)
        {
            AccountNumber = accountNumber;
            Balance = initialBalance;
            WithdrawCount = 0;
        }

        public override void Withdraw(decimal amount)
        {
            if (amount <= 0) throw new ArgumentException("จำนวนเงินถอนต้องมากกว่าศูนย์");
            
            decimal totalDeduction = amount;
            // เงื่อนไข: ถอนได้ไม่เกิน 2 ครั้งฟรี หากเกินถูกหักค่าธรรมเนียมทีหลัง
            bool applyFee = WithdrawCount >= MaxFreeWithdrawals;

            if (applyFee)
            {
                totalDeduction += Fee;
            }

            if (Balance >= totalDeduction)
            {
                Balance -= totalDeduction;
                WithdrawCount++; // นับจำนวนครั้งที่ถอน
                
                TransactionHistory.Add(new TransactionRecord(AccountNumber, "Withdraw", amount, Balance + (applyFee ? Fee : 0)));
                if (applyFee)
                {
                    // แยกรายการบอกค่าธรรมเนียมให้ชัดเจนในตาราง
                    TransactionHistory.Add(new TransactionRecord(AccountNumber, "Fee Deduction", Fee, Balance));
                }
            }
            else
            {
                if (applyFee)
                    throw new InvalidOperationException(string.Format("ยอดเงินในบัญชีไม่เพียงพอ (รวมยอดที่ต้องหักค่าธรรมเนียม {0} บาท)", Fee));
                else
                    throw new InvalidOperationException("ยอดเงินในบัญชีไม่เพียงพอ");
            }
        }
    }

    public class TransactionRecord
    {
        public DateTime Timestamp { get; set; }
        public string AccountNumber { get; set; }
        public string Type { get; set; }
        public decimal Amount { get; set; }
        public decimal ResultBalance { get; set; }

        public TransactionRecord(string accountNumber, string type, decimal amount, decimal resultBalance)
        {
            Timestamp = DateTime.Now;
            AccountNumber = accountNumber;
            Type = type;
            Amount = amount;
            ResultBalance = resultBalance;
        }
    }

    public static class TransactionHistory
    {
        private static readonly List<TransactionRecord> history = new List<TransactionRecord>();

        public static void Add(TransactionRecord record)
        {
            history.Add(record);
            // แจ้งเตือน Form เวลามีข้อมูลเพิ่มเติมเพื่ออัพเดทตาราง
            if (OnHistoryUpdated != null) OnHistoryUpdated.Invoke();
        }

        public static IReadOnlyList<TransactionRecord> GetHistory()
        {
            return history.AsReadOnly();
        }

        public static event Action OnHistoryUpdated;
    }
}
