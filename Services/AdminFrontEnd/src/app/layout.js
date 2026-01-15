import './globals.css'
import { AuthWrap } from "./AuthWrap"
import Header from "./components/header"
import Footer from "./components/footer"

export const metadata = {
  title: "Neubet Official",
};

export default function Layout({ children }) {
  return (
    <html lang="en">
      <head>
        <title> Neubet Official </title>
      </head>
      <body className="bg-neuBlack min-h-screen flex flex-col">
        <Header />
        <main className="flex-1">
          <AuthWrap>
            {children}
          </AuthWrap>
        </main>
        <Footer />
      </body>
    </html>
  );
}
