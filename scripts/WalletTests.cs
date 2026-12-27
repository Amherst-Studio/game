using System;
using Amherst;

static class WalletTests
{
    static void Check(bool ok,string name){
        if(!ok)throw new Exception(name);
    }

    static void Main(){
        var w=new Wallet();
        int count=0,last=0,cash=0,bank=0;
        string reason=null;
        w.Changed+=(moved,why)=>{
            count++;last=moved;reason=why;cash=w.Cash;bank=w.Bank;
        };
        w.RestoreCash(-1);w.RestoreBank(-2);
        Check(cash==0&&bank==0&&count==2&&last==0&&reason==null,"restore without a reward");
        w.RestoreCash(16777216);
        w.Adjust(1,"mission");
        Check(cash==16777217&&last==1&&reason=="mission","one dollar above float precision");
        Check(w.TrySpend(1,"food")&&cash==16777216&&last==-1,"one dollar purchase");
        int before=count;
        Check(!w.TrySpend(cash+1,"home")&&!w.TrySpend(0,"free")&&!w.TrySpend(-1,"negative"),"invalid purchases");
        Check(w.Deposit(-1)==0&&w.Withdraw(1)==0&&count==before,"rejections publish nothing");
        Check(w.Deposit(int.MaxValue)==16777216&&count==before+1&&cash==0&&bank==16777216
            &&last==-16777216&&reason=="stored","one consistent store-all event");
        Check(w.Withdraw(int.MaxValue)==16777216&&bank==0&&cash==16777216&&reason=="taken","take what is available");
        w.Adjust(int.MaxValue,"pay");
        Check(cash==Wallet.CashLimit&&last==Wallet.CashLimit-16777216,"exact cash limit");
        w.RestoreBank(25);
        before=count;
        Check(w.Withdraw(20)==0&&count==before&&bank==25,"full wallet never consumes savings");
        w.Adjust(-3,"fine");
        Check(w.Withdraw(20)==3&&cash==Wallet.CashLimit&&bank==22&&last==3,"partial withdrawal");
        w.RestoreBank(int.MaxValue-1);
        Check(w.Deposit(20)==1&&bank==int.MaxValue&&cash==Wallet.CashLimit-1,"partial deposit");
        Check(w.Deposit(20)==0&&bank==int.MaxValue,"full bank");
        w.Adjust(int.MinValue,"fine");
        Check(cash==0&&bank==int.MaxValue&&last==1-Wallet.CashLimit,"fine leaves savings alone");
        w.RestoreCash(1000000000);
        w.Adjust(1,"pay");
        Check(w.Cash==1000000000&&w.TrySpend(1,"food")&&cash==Wallet.CashLimit,"preserve legacy over-limit balance");

        var random=new Random(95);
        w.RestoreCash(450000000);w.RestoreBank(1500000000);
        for(int i=0;i<10000;i++){
            long sum=(long)w.Cash+w.Bank;
            int amount=random.Next(),prior=w.Cash;
            before=count;
            int moved=i%2==0?w.Deposit(amount):w.Withdraw(amount);
            Check((long)w.Cash+w.Bank==sum&&w.Cash>=0&&w.Cash<=Wallet.CashLimit&&w.Bank>=0,"transfer conservation");
            Check(moved==Math.Abs(w.Cash-prior)&&moved<=amount&&count-before==(moved==0?0:1),"reported transfer");
            Check(cash==w.Cash&&bank==w.Bank,"view matches both balances");
        }
        Console.WriteLine("Wallet checks passed, including 10,000 transfers.");
    }
}
