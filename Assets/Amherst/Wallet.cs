using System;

namespace Amherst
{
    // Whole dollars. One notification per completed transaction, after both balances are final.
    internal sealed class Wallet
    {
        internal const int CashLimit=999999999;
        internal int Cash {get; private set;}
        internal int Bank {get; private set;}
        internal event Action<int,string> Changed;

        // Some older saves rounded the limit up to a billion. Keep those dollars spendable.
        internal void RestoreCash(int cash){
            Cash=Math.Max(0,cash);
            Changed?.Invoke(0,null);
        }
        internal void RestoreBank(int bank){
            Bank=Math.Max(0,bank);
            Changed?.Invoke(0,null);
        }

        // Rewards and fines may be partial. Purchases must be paid in full.
        internal void Adjust(int dollars,string reason){
            int moved=dollars>0?Math.Min(dollars,Math.Max(0,CashLimit-Cash)):Math.Max(dollars,-Cash);
            if(moved==0)return;
            Cash+=moved;
            Changed?.Invoke(moved,reason);
        }
        internal bool TrySpend(int price,string reason){
            if(price<=0||price>Cash)return false;
            Adjust(-price,reason);
            return true;
        }
        internal int Deposit(int requested){
            int amount=Math.Min(requested,Math.Min(Cash,int.MaxValue-Bank));
            if(amount<=0)return 0;
            Bank+=amount;
            Adjust(-amount,"stored");
            return amount;
        }
        internal int Withdraw(int requested){
            int amount=Math.Min(requested,Math.Min(Bank,CashLimit-Cash));
            if(amount<=0)return 0;
            Bank-=amount;
            Adjust(amount,"taken");
            return amount;
        }
    }
}
